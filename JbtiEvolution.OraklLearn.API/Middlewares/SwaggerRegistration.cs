using JbtiEvolution.OraklLearn.API.Middlewares;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Filters;
using System.Reflection;

public static class SwaggerRegistration
{
    const string SWAGGER_TITLE = "Book Generator API";

    public static void AddSwaggerGen(this WebApplicationBuilder builder)
    {
        builder.Services.AddSwaggerGen(c =>
        {
            var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));

            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = SWAGGER_TITLE,
                Version = "v1",
                Contact = new OpenApiContact
                {
                    Name = "Jimmy Bourque",
                    Email = "jbourque@orakllearn.com"
                },
                Description = JbtiEvolution.OraklLearn.API.Properties.Resources.SwaggerSummary
            });

            // Define tags with descriptions
            c.DocumentFilter<TagDescriptionsDocumentFilter>();

            c.AddSecurityDefinition("cookieAuth", new OpenApiSecurityScheme
            {
                Description = "Authenticated through the OraklLearn.API Entra ID cookie session.",
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = "OraklLearn.API"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "cookieAuth"
                        }
                    },
                    []
                }
            });

            c.OperationFilter<DefaultValueOperationFilter>();
            c.EnableAnnotations(); // Required for [SwaggerOperation] to work
            c.ExampleFilters();
        });
    }

    public static void UseSwaggerUI(this WebApplication app, WebApplicationBuilder builder)
    {

        var azureAd = builder.Configuration.GetSection("AzureAd");

        app.UseSwaggerUI(c =>
        {
            c.HeadContent = "<link rel='stylesheet' type='text/css' href='/swagger-custom.css' />";
            c.InjectJavascript("/swagger-custom.js");

            c.SwaggerEndpoint("/swagger/v1/swagger.json", $"{SWAGGER_TITLE} v1");
            c.RoutePrefix = "dev";
            c.DocumentTitle = "[Book Generator] Developer Portal";
            c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
            c.EnableFilter();

        });
    }

    public static void AddExamplesFromNamespace(this IServiceCollection services, string targetNamespace)
    {
        // Get the current assembly
        var assembly = Assembly.GetExecutingAssembly();

        // Find all types in the specified namespace that implement IExamplesProvider<T>
        var exampleTypes = assembly.GetTypes()
            .Where(t => t.Namespace == targetNamespace &&
                        t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IExamplesProvider<>)))
            .ToList();

        // Register each example provider
        foreach (var exampleType in exampleTypes)
        {
            services.AddSwaggerExamplesFromAssemblyOf(exampleType);
        }
    }
}
