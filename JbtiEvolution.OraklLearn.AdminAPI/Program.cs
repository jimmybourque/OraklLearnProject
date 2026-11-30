using JbtiEvolution.OraklLearn.AdminAPI.Middlewares;
using JbtiEvolution.OraklLearn.AdminAPI.Models;
using JbtiEvolution.OraklLearn.AdminAPI.SwaggerExamples;
using JbtiEvolution.OraklLearn.Catalog.Dto.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Core.Telemetry;
using JbtiEvolution.OraklLearn.Diagnostics;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Security.Middlewares;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Filters;
using System.Reflection;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.AdminAPI;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration.AddJsonFile("appsettings.secrets.json", optional: true, reloadOnChange: true);
        builder.Configuration.AddEnvironmentVariables();
        builder.Services.AddApplicationInsightsTelemetry();
        builder.Services.AddSingleton<ITelemetryInitializer>(new ApplicationInsightsServiceNameInitializer(
            builder.Configuration["ApplicationInsights:ServiceName"] ?? "admin-portal"));
        builder.Services.AddHostedService<ApplicationInsightsHeartbeatService>();
        builder.Services.AddOraklLearnDiagnostics(options =>
            options.WorkspaceId = builder.Configuration["ApplicationInsights:WorkspaceId"]);

        builder.Services.Configure<StorageSettings>(builder.Configuration.GetSection("Storage"));
        builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));
        builder.Services.Configure<OpenIdSettings>(builder.Configuration.GetSection("OpenId"));
        builder.Services.Configure<IndexerQueueSettings>(builder.Configuration.GetSection("Indexer"));
        builder.Services.Configure<List<MutexSettings>>(builder.Configuration.GetSection("Mutex"));
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            // Azure Application Proxy terminates the public HTTPS request and forwards it to the local HTTP endpoint.
            // These headers let ASP.NET Core rebuild the original external request values before authentication runs.
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;

            // When a public callback URL is configured, trust only that forwarded host for generated auth URLs.
            var forwardedHost = GetForwardedHostFromCallback(builder.Configuration["AzureAd:CallbackPath"]);
            if (!string.IsNullOrWhiteSpace(forwardedHost))
            {
                options.AllowedHosts.Add(forwardedHost);
            }
        });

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

        builder.Services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
            });

        builder.AddSwaggerGen();
        builder.Services.AddExamplesFromNamespace(typeof(CostingProfileExample).Namespace!);
        builder.Services.AddSwaggerExamplesFromAssemblyOf<SearchResponseExample>();

        builder.AddAzureAdAuthentication(builder.Configuration.GetSection(ApplicationRoleSettings.SectionName));
        builder.Services.AddSecuritySettings(builder.Configuration);
        builder.Services.AddConfiguredCors(builder.Configuration);
        builder.Services.AddApiRateLimiting(builder.Configuration);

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

        app.UseForwardedHeaders();
        app.UseRouting();
        app.UseSecurityHeaders();
        app.UseConfiguredCors();

        // Browser assets must not each start an OIDC challenge while the initial
        // page sign-in is in progress. The Admin HTML entry point remains behind
        // authentication; this branch serves only non-HTML static files.
        app.UseWhen(
            context => IsPublicStaticAsset(context.Request.Path),
            staticFiles => staticFiles.UseStaticFiles());

        AzureAdAuthenticationMiddleware.UseAzureAdAuthentication(app, new(false, true, true));
        app.UseMiddleware<OpenIdDownstreamBootstrap>();

        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseApiRateLimiting();

        if (app.Environment.IsDevelopment())
        {
            app.UseMiddleware<MaintenanceSimulationMiddleware>("/");
        }

        if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
        {
            app.UseSwagger();
            app.UseSwaggerUI(builder);
        }

        app.UseMiddleware<RequestGateMiddleware>();

        app.MapGet("/api/version", () => Results.Ok(new { version = serviceVersion }))
            .AllowAnonymous();
        app.MapControllers();
        app.MapFallbackToFile(Constants.IndexHtml).RequireAuthorization();

        app.Run();
    }

    private static string? GetForwardedHostFromCallback(string? configuredCallback)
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

    private static string GetServiceVersion(Assembly assembly) =>
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? assembly.GetName().Version?.ToString(3)
        ?? "unknown";

    private static bool IsPublicStaticAsset(PathString path)
    {
        var fileName = Path.GetFileName(path.Value);
        return !string.IsNullOrWhiteSpace(fileName) &&
            Path.HasExtension(fileName) &&
            !fileName.EndsWith(".html", StringComparison.OrdinalIgnoreCase);
    }
}
