using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Core.Scheduling;
using JbtiEvolution.OraklLearn.Core.Telemetry;
using JbtiEvolution.OraklLearn.Indexer.Services;
using JbtiEvolution.OraklLearn.Indexer.Workers;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Storing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.ApplicationInsights.Extensibility;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile("appsettings.secrets.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();
builder.Services.AddApplicationInsightsTelemetryWorkerService();
builder.Services.AddSingleton<ITelemetryInitializer>(new ApplicationInsightsServiceNameInitializer(
    builder.Configuration["ApplicationInsights:ServiceName"] ?? "indexer"));
builder.Services.AddHostedService<ApplicationInsightsHeartbeatService>();

const string STORAGE = "Storage";
builder.Services
    .AddOptions<StorageSettings>()
    .Bind(builder.Configuration.GetSection(STORAGE))
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.AccountName), $"{STORAGE}:{nameof(StorageSettings.AccountName)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.AccountKey), $"{STORAGE}:{nameof(StorageSettings.AccountKey)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.CatalogContainer), $"{STORAGE}:{nameof(StorageSettings.CatalogContainer)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.ProfileContainer), $"{STORAGE}:{nameof(StorageSettings.ProfileContainer)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.IndexerContainer), $"{STORAGE}:{nameof(StorageSettings.IndexerContainer)} is required.")
    .ValidateOnStart();


const string SERVICE_BUS = "ServiceBus";
builder.Services
    .AddOptions<ServiceBusSettings>()
    .Bind(builder.Configuration.GetSection(SERVICE_BUS))
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.ConnectionString), $"{SERVICE_BUS}:{nameof(ServiceBusSettings.ConnectionString)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.QueueName), $"{SERVICE_BUS}:{nameof(ServiceBusSettings.QueueName)} is required.")
    .Validate(settings => settings.DataIntegrityAllowedMinutes > 0, $"{SERVICE_BUS}:{nameof(ServiceBusSettings.DataIntegrityAllowedMinutes)} must be greater than zero.")
    .ValidateOnStart();

const string INDEXER = "Indexer";
builder.Services
    .AddOptions<IndexerSettings>()
    .Bind(builder.Configuration.GetSection(INDEXER))
    .ValidateOnStart();

builder.Services.AddOptions<List<MutexSettings>>().Bind(builder.Configuration.GetSection("Mutex"));

builder.Services.AddSingleton<IStorage>(sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;

    return new AzBlobStorage(new BlobSettings(
        storageSettings.AccountName, storageSettings.CatalogContainer, storageSettings.AccountKey));
});

builder.Services.AddSingleton(sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;
    var settings = new BlobSettings(storageSettings.AccountName, storageSettings.CatalogContainer, storageSettings.AccountKey);
    return new CatalogStorageService(new AzBlobStorage(settings));
});

builder.Services.AddSingleton(sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;
    var settings = new BlobSettings(storageSettings.AccountName, storageSettings.ProfileContainer, storageSettings.AccountKey);
    return new ProfileStorageService(new AzBlobStorage(settings));
});

builder.Services.AddSingleton(sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;
    var settings = new BlobSettings(storageSettings.AccountName, storageSettings.IndexerContainer, storageSettings.AccountKey);
    return new IndexerStorageService(new AzBlobStorage(settings));
});

builder.Services.AddSingleton<AudioService>();
builder.Services.AddSingleton<IndexingCommandProcessor>();
builder.Services.AddSingleton<ProfileRelationshipCommandProcessor>();
builder.Services.AddSingleton<QueueListenerService>();

builder.Services.AddHostedService<IndexerWorker>();

builder.Services.AddSingleton<StorageMutex>(static sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;
    var mutexSettings = sp.GetRequiredService<IOptions<List<MutexSettings>>>().Value?
        .FirstOrDefault(item => item.Name == ObjectExtensions.Mutex_DataIntegrity)
        ?? throw new InvalidOperationException($"Required mutex configuration '{ObjectExtensions.Mutex_DataIntegrity}' was not found.");

    return new(ObjectExtensions.Mutex_DataIntegrity,
        new BlobSettings(storageSettings.AccountName, ObjectExtensions.MutexStorage_Container, storageSettings.AccountKey),
        mutexSettings);
});

builder.Services.AddHostedService(sp => sp.GetRequiredService<StorageMutex>());

builder.Services.AddSingleton<IScheduledJobRunner>(sp =>
    new DataIntegrityService(sp.GetRequiredService<CatalogStorageService>(),
        sp.GetRequiredService<ProfileStorageService>(),
        sp.GetRequiredService<IndexerStorageService>(),
        sp.GetRequiredService<IOptions<IndexerSettings>>(),
        sp.GetRequiredService<StorageMutex>()));

builder.Services
    .AddOptions<ScheduledJobsOptions>()
    .Bind(builder.Configuration.GetSection("Integrity:Task"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHostedService<ScheduledJobsWorker>();

await builder.Build().RunAsync();
