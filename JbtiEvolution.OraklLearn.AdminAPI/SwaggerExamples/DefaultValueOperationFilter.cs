using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace JbtiEvolution.OraklLearn.AdminAPI.SwaggerExamples;

public sealed class DefaultValueOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.Parameters is null)
            return;

        foreach (var parameter in operation.Parameters)
        {
            if (parameter.Name.Equals("language", StringComparison.OrdinalIgnoreCase))
            {
                parameter.Description = "Indicate the supported language context for the service. Supported values are 'en' or 'fr'.";
                parameter.Example = new OpenApiString("en");
            }
        }
    }
}
