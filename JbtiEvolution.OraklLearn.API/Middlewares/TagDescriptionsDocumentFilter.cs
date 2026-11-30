using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace JbtiEvolution.OraklLearn.API.Middlewares
{
    public class TagDescriptionsDocumentFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            swaggerDoc.Tags = new List<OpenApiTag>
            {
                new OpenApiTag
                {
                    Name = "transaction",
                    Description = "All operations are handled through event-driven transactions."
                },
                new OpenApiTag
                {
                    Name = "state",
                    Description = "All transaction state operations are handled by all controllers."
                },
                new OpenApiTag
                {
                    Name = "review",
                    Description = "All operations related to text review handled by all controllers."
                },
                new OpenApiTag
                {
                    Name = "semantic",
                    Description = "All operations related to the semantic text generator handled by all controllers."
                }
            };
        }
    }
}
