using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Core.Telemetry;
using JbtiEvolution.OraklLearn.Diagnostics.Services;
using JbtiEvolution.OraklLearn.Generator.Host;
using JbtiEvolution.OraklLearn.Generator.Host.Processing;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile("appsettings.secrets.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();
builder.Services.AddApplicationInsightsTelemetryWorkerService(options =>
{
    // Keep every telemetry item produced by this worker. This is required for exact diagnostics totals.
    options.EnableAdaptiveSampling = false;
});
var serviceName = builder.Configuration["ApplicationInsights:ServiceName"] ?? "generator";
var activeQueue = builder.Configuration["ServiceBus:ActiveQueue"];

if (!string.IsNullOrWhiteSpace(activeQueue))
{
    serviceName = $"{serviceName}-{activeQueue}";
}

builder.Services.AddSingleton<ITelemetryInitializer>(new ApplicationInsightsServiceNameInitializer(serviceName));
builder.Services.AddSingleton<IApplicationInsightsDiagnostics, ApplicationInsightsDiagnostics>();
builder.Services.AddHostedService<ApplicationInsightsHeartbeatService>();

builder.Services.Configure<StorageSettings>(builder.Configuration.GetSection("Storage"));

Settings.Initialize(builder.Configuration);
builder.Services.AddSecuritySettings(builder.Configuration);

builder.Services.AddSingleton<ProcessorFactory>();
builder.Services.AddSingleton<Sheduler>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Sheduler>());
builder.Services.Configure<List<MutexSettings>>(builder.Configuration.GetSection("Mutex"));

builder.Services.AddSingleton(sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;
    var mutexSettings = sp.GetRequiredService<IOptions<List<MutexSettings>>>().Value?
        .First(item => item.Name == ObjectExtensions.Mutex_DataIntegrity);

    _ = mutexSettings ?? throw new ArgumentNullException($"Mutex:{ObjectExtensions.Mutex_DataIntegrity}");

    StorageMutex mutex = new(Environment.MachineName, ObjectExtensions.Mutex_DataIntegrity,
        new BlobSettings(storageSettings.AccountName, ObjectExtensions.MutexStorage_Container, storageSettings.AccountKey),
        mutexSettings);

    mutex.RegisterValidator(sp.GetRequiredService<Sheduler>());

    return mutex;
});

builder.Services.AddHostedService(sp => sp.GetRequiredService<StorageMutex>());


var host = builder.Build();

// Used by the ProcessorFactory static class
StorageMutexAccessor.Initialize(host.Services.GetRequiredService<StorageMutex>());

await host.RunAsync();
