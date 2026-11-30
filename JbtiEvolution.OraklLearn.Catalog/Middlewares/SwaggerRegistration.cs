using JbtiEvolution.OraklLearn.Catalog.Middlewares;
using Microsoft.OpenApi.Models;
using System.Reflection;

public static class SwaggerRegistration
{
    private const string SwaggerTitle = "OraklLearn Catalog API";
    private const string SwaggerDescription = "The Catalog API exposes catalog operations for OraklLearn published content.";

    public static void AddSwaggerGen(this WebApplicationBuilder builder)
    {
        var azureAd = builder.Configuration.GetSection("AzureAd");
        var scope = azureAd["Scope"];
        var clientId = azureAd["ClientId"];
        var instance = azureAd["Instance"];
        var tenantId = azureAd["TenantId"];
        var authorityBaseUrl = $"{instance}{tenantId}";

        var hasOAuthConfiguration = !string.IsNullOrWhiteSpace(scope)
            && !string.IsNullOrWhiteSpace(clientId)
            && !string.IsNullOrWhiteSpace(instance)
            && !string.IsNullOrWhiteSpace(tenantId);

        builder.Services.AddSwaggerGen(options =>
        {
            var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }

            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = SwaggerTitle,
                Version = "v1",
                Contact = new OpenApiContact
                {
                    Name = "Jimmy Bourque",
                    Email = "jbourque@orakllearn.com"
                },
                Description = SwaggerDescription
            });

            options.DocumentFilter<TagDescriptionsDocumentFilter>();
            options.OperationFilter<DefaultValueOperationFilter>();
            options.EnableAnnotations();

            if (!hasOAuthConfiguration)
            {
                return;
            }

            options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
            {
                Description = "You will now be redirected to the OraklLearn Authentication service to securely verify your identity.",
                Type = SecuritySchemeType.OAuth2,
                Flows = new OpenApiOAuthFlows
                {
                    AuthorizationCode = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri($"{authorityBaseUrl}/oauth2/v2.0/authorize"),
                        TokenUrl = new Uri($"{authorityBaseUrl}/oauth2/v2.0/token"),
                        Scopes = new Dictionary<string, string>
                        {
                            { scope!, "The custom scope is specified in the 'AzureAd:Scope' section of the 'appsettings.json' file." }
                        }
                    }
                }
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "oauth2"
                        }
                    },
                    new[] { scope! }
                }
            });
        });
    }

    public static void UseSwaggerUI(this WebApplication app, WebApplicationBuilder builder)
    {
        var azureAd = builder.Configuration.GetSection("AzureAd");
        var scope = azureAd["Scope"];
        var clientId = azureAd["ClientId"];

        app.UseSwaggerUI(options =>
        {
            options.HeadContent = "<link rel='stylesheet' type='text/css' href='/swagger-custom.css' />";
            options.InjectJavascript("/swagger-custom.js");
            options.SwaggerEndpoint("/swagger/v1/swagger.json", $"{SwaggerTitle} v1");
            options.RoutePrefix = "dev";
            options.DocumentTitle = "[OraklLearn Catalog] Developer Portal";
            options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
            options.EnableFilter();

            if (string.IsNullOrWhiteSpace(scope) || string.IsNullOrWhiteSpace(clientId))
            {
                return;
            }

            options.OAuthScopes(scope);
            options.OAuthClientId(clientId);
            options.OAuthScopeSeparator(" ");
            options.OAuthUsePkce();
        });
    }
}
