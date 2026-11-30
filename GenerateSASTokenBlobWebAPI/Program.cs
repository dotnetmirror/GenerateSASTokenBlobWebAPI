using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var containerName = builder.Configuration.GetValue<string>("AzureStorage:ContainerName");
var connectionString = builder.Configuration.GetValue<string>("AzureStorage:ConnectionString");

builder.Services.AddSingleton(new BlobServiceClient(connectionString));

var app = builder.Build();

//Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.MapGet("/files/{fileName}/download-url",
    async (string fileName, BlobServiceClient service) =>
    {
        // TODO: authorize user for this file first!
        var startsOn = DateTimeOffset.UtcNow.AddMinutes(-5); // clock-skew buffer
        var expiresOn = DateTimeOffset.UtcNow.AddMinutes(10); // short-lived

        // 1. Get a reference to the blob
        var blobClient = service
            .GetBlobContainerClient(containerName)
            .GetBlobClient(fileName);


        // 2. Describe what access to grant
        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            BlobName = fileName,
            Resource = "b",              // b = single blob
            StartsOn = startsOn,
            ExpiresOn = expiresOn,
            Protocol = SasProtocol.Https
        };
        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        // 3. Sign it and build the final URL
        // Full URI with SAS token appended
        Uri sasUri = blobClient.GenerateSasUri(sasBuilder);

        return Results.Ok(new { url = sasUri, expiresOn });
    });

app.Run();
