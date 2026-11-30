using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class ContentWriterRequestExample : IExamplesProvider<ContentWriterRequest>
    {
        public ContentWriterRequest GetExamples()
        {
            return new ContentWriterRequest()
            {
                Book = new BookEditorDtoExample().GetExamples(),
                Settings = new ContentWriterSettingsDto()
                {
                    Scope = ContentWriterScope.Summary,
                    WriteTitle = true,
                    WriteContent = true,
                    WriteTags = true,
                    WriteExternalReferences = false
                }
            };
        }
    }


    public class ContentWriterTransactionDtoExample : IExamplesProvider<ContentWriterTransactionDto>
    {
        public ContentWriterTransactionDto GetExamples()
        {
            return new ContentWriterTransactionDto()
            {
                Scope = ContentWriterScope.Summary,
                WrittenTitle = "Building a plane for home",
                WrittenContent = "Building a plane can be a huge challenge (...)",
                WrittenTags = ["Sample", "Book", "Summary"]
            };
        }
    }

    //public class ContentWriterTransactionDtoExample : IMultipleExamplesProvider<ContentWriterTransactionDto>
    //{
    //    IEnumerable<SwaggerExample<ContentWriterTransactionDto>> IMultipleExamplesProvider<ContentWriterTransactionDto>.GetExamples() => new List<SwaggerExample<ContentWriterTransactionDto>>
    //    {
    //        new SwaggerExample<ContentWriterTransactionDto> {
    //            Name = $"{typeof(ContentWriterScope).Name}.{ContentWriterScope.Summary}",
    //            Value = new ContentWriterTransactionDto
    //            {
    //                Scope = ContentWriterScope.Summary,
    //                Title = "Building a plane for home",
    //                Content = "Building a plane can be a huge challenge (...)",
    //                Tags = [ "Sample", "Book", "Summary" ]
    //            }
    //        },
    //        new SwaggerExample<ContentWriterTransactionDto> {
    //            Name = $"{typeof(ContentWriterScope).Name}.{ContentWriterScope.Chapter}",
    //            Value = new ContentWriterTransactionDto
    //            {
    //                Scope = ContentWriterScope.Chapter,
    //                Title = "Procedures",
    //                Content = "This chapter introduces procedures to take in condideration (...)",
    //                RelatedContents = [ "Related Article 1", "Related Article 2" ]
    //            }
    //        },
    //        new SwaggerExample<ContentWriterTransactionDto> {
    //            Name = $"{typeof(ContentWriterScope).Name}.{ContentWriterScope.Introduction}|{ContentWriterScope.Conclusion}",
    //            Value = new ContentWriterTransactionDto
    //            {
    //                Scope = ContentWriterScope.Introduction,
    //                Content = "You wanna build your own plane? (...)",
    //            }
    //        }
    //    };
    //}
}
