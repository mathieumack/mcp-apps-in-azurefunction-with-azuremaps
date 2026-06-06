using Azure.Monitor.OpenTelemetry.Exporter;
using AzureMapsMcpFunction.Resources;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Register the HTML resource generator so the resource handler can return
// self-contained HTML (API key + POI data embedded) without a postMessage round-trip.
builder.Services.AddSingleton<AzureMapsHtmlResource>();

builder.Services.AddOpenTelemetry()
    .UseFunctionsWorkerDefaults()
    .UseAzureMonitorExporter();

builder.Build().Run();
