using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PgpFunctionApp.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        // Register the Azure Blob Storage client using the Functions storage connection.
        // The connection string is required and validated at startup.
        var connectionString = context.Configuration["AzureWebJobsStorage"]
            ?? throw new InvalidOperationException("AzureWebJobsStorage configuration is required.");

        services.AddSingleton(new BlobServiceClient(connectionString));
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        services.AddScoped<IPgpService, PgpService>();

        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
    })
    .Build();

await host.RunAsync();
