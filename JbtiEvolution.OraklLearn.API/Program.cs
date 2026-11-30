using JbtiEvolution.OraklLearn.API;
using JbtiEvolution.OraklLearn.API.Middlewares;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Core.Telemetry;
using JbtiEvolution.OraklLearn.Diagnostics;
using JbtiEvolution.OraklLearn.Diagnostics.Middlewares;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Security.Middlewares;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.ApplicationInsights.Extensibility;
using System.Reflection;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.secrets.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();
builder.Services.AddApplicationInsightsTelemetry();
builder.Services.AddSingleton<ITelemetryInitializer>(new ApplicationInsightsServiceNameInitializer(
    builder.Configuration["ApplicationInsights:ServiceName"] ?? "user-portal"));
builder.Services.AddHostedService<ApplicationInsightsHeartbeatService>();
builder.Services.AddOraklLearnDiagnostics();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;

    var forwardedHost = GetForwardedHostFromCallback(builder.Configuration["AzureAd:CallbackPath"]);
    if (!string.IsNullOrWhiteSpace(forwardedHost))
    {
        options.AllowedHosts.Add(forwardedHost);
    }
});

builder.AddAzureAdAuthentication(builder.Configuration.GetSection(ApplicationRoleSettings.SectionName));
builder.Services.AddSecuritySettings(builder.Configuration);
builder.Services.AddConfiguredCors(builder.Configuration);
builder.Services.AddApiRateLimiting(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problemDetails = new ValidationProblemDetails(context.ModelState);
            return new BadRequestObjectResult(problemDetails);
        };
    });

builder.AddSwaggerGen();


const string CATALOG = "Catalog";
builder.Services
    .AddOptions<CatalogApiSettings>()
    .Bind(builder.Configuration.GetSection(CATALOG))
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.BaseUrl), $"{CATALOG}:{nameof(CatalogApiSettings.BaseUrl)} is required.")
    .Validate(settings => settings.Scopes?.Length > 0, $"{CATALOG}:{nameof(CatalogApiSettings.Scopes)} is required.")
    .ValidateOnStart();

builder.Services.AddHttpClient("CatalogApi", (serviceProvider, client) =>
{
    CatalogApiSettings settings = serviceProvider.GetRequiredService<IOptions<CatalogApiSettings>>().Value;

    if (!string.IsNullOrWhiteSpace(settings.BaseUrl))
        client.BaseAddress = new Uri(settings.BaseUrl, UriKind.Absolute);
});

builder.Services.Configure<StorageSettings>(builder.Configuration.GetSection("Storage"));
builder.Services.Configure<ExamManagerSettings>(builder.Configuration.GetSection("ExamManagerSettings"));
builder.Services.Configure<RevisionSettings>(builder.Configuration.GetSection("RevisionSettings"));
builder.Services.Configure<ServiceBusDto>(builder.Configuration.GetSection("ServiceBus"));
builder.Services.Configure<ApiSettingsDto>(builder.Configuration.GetSection("ApiSettings"));
builder.Services.Configure<ModelPolicies>(builder.Configuration.GetSection("ModelPolicies"));
builder.Services.Configure<IndexerSettings>(builder.Configuration.GetSection("Indexer"));
builder.Services.Configure<OpenIdSettings>(builder.Configuration.GetSection("OpenId"));
builder.Services.Configure<List<MutexSettings>>(builder.Configuration.GetSection("Mutex"));


builder.Services.AddExamplesFromNamespace(typeof(ExamSettingsExample).Namespace!);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddSingleton<StorageMutex>(sp =>
{
    var storageSettings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;
    var mutexSettings = sp.GetRequiredService<IOptions<List<MutexSettings>>>().Value?
        .FirstOrDefault(item => item.Name == ObjectExtensions.Mutex_DataIntegrity)
        ?? throw new InvalidOperationException($"Required mutex configuration '{ObjectExtensions.Mutex_DataIntegrity}' was not found.");

    return new(Environment.MachineName, ObjectExtensions.Mutex_DataIntegrity,
        new BlobSettings(storageSettings.AccountName, ObjectExtensions.MutexStorage_Container, storageSettings.AccountKey),
        mutexSettings);
});

builder.Services.AddHostedService(sp => sp.GetRequiredService<StorageMutex>());

var app = builder.Build();
var serviceVersion = GetServiceVersion(typeof(Program).Assembly);

// Check the configuration integrity
IOptions<ServiceBusDto> serviceBus = (app.Services.GetService(typeof(IOptions<ServiceBusDto>)) as IOptions<ServiceBusDto>)!;
serviceBus!.Value.Valid();

app.UseForwardedHeaders();
app.UseRouting();
app.UseSecurityHeaders();
app.UseConfiguredCors();
// This runs after routing so it can identify controller endpoints, and before
// authentication so it also observes anonymous and rejected API calls.
app.UseMiddleware<UserActivityMetricsMiddleware>();
AzureAdAuthenticationMiddleware.UseAzureAdAuthentication(app, new(true, false));
app.UseMiddleware<OpenIdDownstreamBootstrap>();

if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.UseSwagger();
    app.UseSwaggerUI(builder);
}

app.UseStaticFiles();
app.UseApiRateLimiting();

if (app.Environment.IsDevelopment())
{
    app.UseMiddleware<MaintenanceSimulationMiddleware>(Constants.IndexHtml);
}

app.UseMiddleware<RequestGateMiddleware>();

app.MapGet("/docs/config.js", (IOptions<ApiSettingsDto> apiSettings) =>
{
    // This keeps the promo page free of hardcoded environment URLs while still letting
    // the browser receive the value from server-side configuration.

    var script = $"window.orakllearnPromoConfig = {{ adminPortalUrl: {JsonTool.From(apiSettings.Value.AdminPortalUrl)} }};";
    return Results.Text(script, "application/javascript");
}).AllowAnonymous();

app.MapGet("/api/version", () => Results.Ok(new { version = serviceVersion }))
    .AllowAnonymous();

app.MapControllers();
app.MapFallbackToFile(Constants.IndexHtml).AllowAnonymous();

app.Run();

static string? GetForwardedHostFromCallback(string? configuredCallback)
{
    if (string.IsNullOrWhiteSpace(configuredCallback) ||
        string.Equals(configuredCallback, "__override__value__", StringComparison.Ordinal))
    {
        return null;
    }

    return Uri.TryCreate(configuredCallback, UriKind.Absolute, out var callbackUri)
        ? callbackUri.Host
        : null;
}

static string GetServiceVersion(Assembly assembly) =>
    assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
    ?? assembly.GetName().Version?.ToString(3)
    ?? "unknown";
