using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace JbtiEvolution.OraklLearn.AdminAPI.Middlewares;

public sealed class TagDescriptionsDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        swaggerDoc.Tags =
        [
            new OpenApiTag
            {
                Name = "Costing",
                Description = "Operations for the default costing profile."
            },
            new OpenApiTag
            {
                Name = "Catalog",
                Description = "Operations proxied to the OraklLearn catalog API."
            },
            new OpenApiTag
            {
                Name = "UserProfiles",
                Description = "Operations for managing user profiles."
            }
        ];
    }
}
