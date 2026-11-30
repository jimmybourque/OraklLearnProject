using Microsoft.OpenApi.Any;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace JbtiEvolution.OraklLearn.Catalog.Middlewares;

public sealed class DefaultValueOperationFilter : IOperationFilter
{
    public void Apply(Microsoft.OpenApi.Models.OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.Parameters == null)
        {
            return;
        }

        foreach (var parameter in operation.Parameters)
        {
            if (parameter.Name == "language")
            {
                parameter.Description = "Indicate the supported language context for the service. Supported values are 'en' or 'fr'.";
                parameter.Example = new OpenApiString("en");
            }
        }
    }
}
