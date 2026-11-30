using JbtiEvolution.OraklLearn.Catalog.Configuration;
using JbtiEvolution.OraklLearn.Core.Telemetry;
using JbtiEvolution.OraklLearn.Catalog.Processors;
using JbtiEvolution.OraklLearn.Catalog.Services;
using JbtiEvolution.OraklLearn.Catalog.Workers;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Security.Middlewares;
using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Microsoft.ApplicationInsights.Extensibility;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.secrets.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();
builder.Services.AddApplicationInsightsTelemetry();
builder.Services.AddSingleton<ITelemetryInitializer>(new ApplicationInsightsServiceNameInitializer(
    builder.Configuration["ApplicationInsights:ServiceName"] ?? "catalogue"));
builder.Services.AddHostedService<ApplicationInsightsHeartbeatService>();

const string STORAGE = "CatalogStorage";
builder.Services
    .AddOptions<CatalogStorageSettings>()
    .Bind(builder.Configuration.GetSection(STORAGE))
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.AccountName), $"{STORAGE}:{nameof(CatalogStorageSettings.AccountName)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.AccountKey), $"{STORAGE}:{nameof(CatalogStorageSettings.AccountKey)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.CatalogContainer), $"{STORAGE}:{nameof(CatalogStorageSettings.CatalogContainer)} is required.")
    .ValidateOnStart();

const string CATALOG = "Catalog";
builder.Services
    .AddOptions<CatalogSettings>()
    .Bind(builder.Configuration.GetSection(CATALOG))
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.BookIndexBlobName), $"{STORAGE}:{nameof(CatalogSettings.BookIndexBlobName)} is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.ExamIndexBlobName), $"{STORAGE}:{nameof(CatalogSettings.ExamIndexBlobName)} is required.")
    .Validate(settings => settings.BucketLockingMaxDuration > 100, $"{STORAGE}:{nameof(CatalogSettings.BucketLockingMaxDuration)} must be 100 milliseconds or greater.")
    .Validate(settings => settings.CacheSyncInterval > 5, $"{STORAGE}:{nameof(CatalogSettings.CacheSyncInterval)} must be 5 seconds or greater.")
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));
builder.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
{
    // Microsoft Entra can issue an access token whose audience is either the
    // application (client) ID or its Application ID URI. Both forms identify
    // this Catalog API; accepting only one rejects an otherwise valid OBO token.
    var catalogClientId = builder.Configuration["AzureAd:ClientId"];
    if (!string.IsNullOrWhiteSpace(catalogClientId))
    {
        options.TokenValidationParameters.ValidAudiences =
        [
            catalogClientId,
            $"api://{catalogClientId}",
        ];
    }
});
builder.Services.AddSecuritySettings(builder.Configuration);
builder.Services.Configure<OpenIdSettings>(builder.Configuration.GetSection("OpenId"));
builder.Services.AddApiRateLimiting(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.AddSwaggerGen();


builder.Services.AddSingleton<IStorage>(sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<CatalogStorageSettings>>().Value;

    return new AzBlobStorage(new BlobSettings(
        storageSettings.AccountName, storageSettings.CatalogContainer, storageSettings.AccountKey));
});

builder.Services.AddSingleton<CatalogStorageService>();
builder.Services.AddSingleton<BookCacheProcessor>();
builder.Services.AddSingleton<CatalogSearchProcessor>();
builder.Services.AddSingleton<ExamCacheProcessor>();
builder.Services.AddHostedService<CacheWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.UseSwagger();
    app.UseSwaggerUI(builder);
}

app.UseSecurityHeaders();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseApiRateLimiting();
app.MapControllers();

app.Run();
