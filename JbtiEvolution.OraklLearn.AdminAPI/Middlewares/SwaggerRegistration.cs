using JbtiEvolution.OraklLearn.AdminAPI.SwaggerExamples;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Filters;
using System.Reflection;

namespace JbtiEvolution.OraklLearn.AdminAPI.Middlewares;

public static class SwaggerRegistration
{
    private const string SwaggerTitle = "Book Generator Admin API";

    public static void AddSwaggerGen(this WebApplicationBuilder builder)
    {
        builder.Services.AddSwaggerGen(options =>
        {
            string xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));

            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = SwaggerTitle,
                Version = "v1",
                Contact = new OpenApiContact
                {
                    Name = "Jimmy Bourque",
                    Email = "jbourque@orakllearn.com"
                },
                Description = "Administrative endpoints for OraklLearn."
            });

            options.DocumentFilter<TagDescriptionsDocumentFilter>();

            options.AddSecurityDefinition("cookieAuth", new OpenApiSecurityScheme
            {
                Description = "Authenticated through the OraklLearn.Admin Entra ID cookie session.",
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = "OraklLearn.Admin"
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

            options.OperationFilter<DefaultValueOperationFilter>();
            options.EnableAnnotations();
            options.ExampleFilters();
        });
    }

    public static void UseSwaggerUI(this WebApplication app, WebApplicationBuilder builder)
    {
        app.UseSwaggerUI(options =>
        {
            options.HeadContent = "<link rel='stylesheet' type='text/css' href='/swagger-custom.css' />";
            options.InjectJavascript("/swagger-custom.js");
            options.SwaggerEndpoint("/swagger/v1/swagger.json", $"{SwaggerTitle} v1");
            options.RoutePrefix = "dev";
            options.DocumentTitle = "[Book Generator Admin] Developer Portal";
            options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
        });
    }

    public static void AddExamplesFromNamespace(this IServiceCollection services, string targetNamespace)
    {
        Assembly assembly = Assembly.GetExecutingAssembly();

        var exampleTypes = assembly.GetTypes()
            .Where(type => type.Namespace == targetNamespace &&
                type.GetInterfaces().Any(@interface =>
                    @interface.IsGenericType &&
                    @interface.GetGenericTypeDefinition() == typeof(IExamplesProvider<>)))
            .ToList();

        foreach (var exampleType in exampleTypes)
            services.AddSwaggerExamplesFromAssemblyOf(exampleType);
    }
}
