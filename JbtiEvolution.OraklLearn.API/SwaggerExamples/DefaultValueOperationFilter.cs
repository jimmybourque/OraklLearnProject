using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class DefaultValueOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.Parameters == null) return;

            foreach (var param in operation.Parameters)
            {
                if (param.Name == "projectId")
                {
                    param.Description = "The unique identifier of the project.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString(Guid.NewGuid().ToString());
                }

                if (param.Name == "sessionId")
                {
                    param.Description = "The unique identifier of the session.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString(Guid.NewGuid().ToString());
                }

                if (param.Name == "language")
                {
                    param.Description = "Indicate the supported language context for the service. Supported values are 'en' or 'fr'.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString("en");
                }

                if (param.Name == "bid")
                {
                    param.Description = "The unique identifier of the book.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString(Guid.NewGuid().ToString());
                }

                if (param.Name == "eid")
                {
                    param.Description = "The unique identifier of the exam.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString(Guid.NewGuid().ToString());
                }

                if (param.Name == "t")
                {
                    param.Description = "The unique identifier of the transaction.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString(Guid.NewGuid().ToString());
                }

                if (param.Name == "imageid")
                {
                    param.Description = "The image idbook's section index.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString(
                        $"john@server.com/{Guid.NewGuid()}.{Guid.NewGuid().ToString()[..8]}.{ObjectExtensions.CachedJpeg}");
                }

                if (param.Name == "contenttype")
                {
                    param.Description = "The image file content type.";
                    param.Example = new Microsoft.OpenApi.Any.OpenApiString(UploadImageContentTypes.Jpeg.ToString());
                }
            }
        }
    }
}
