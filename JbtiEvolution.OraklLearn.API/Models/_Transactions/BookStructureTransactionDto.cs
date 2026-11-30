using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookStructureTransactionDto : TransactionDto
    {
        public BookStructureTransactionDto() { }

        public BookStructureTransactionDto(BookStructureTransaction data)
            : base(data)
        {
            Subject = data.Settings!.Subject;
            Keywords = data.Settings.Keywords;

            // Clone
            Structure = data.Structure == null ? null : JsonTool.Clone(data.Structure);
        }

        [SwaggerSchema("A brief sentence provided by the user describing the book.")]
        [JsonPropertyName("subject")]
        public string? Subject { get; set; }

        [SwaggerSchema("Keywords provided by the user to identify relevant information for inclusion in the book.")]
        [JsonPropertyName("keywords")]
        public string? Keywords { get; set; }

        [SwaggerSchema("the book structure that was generated.")]
        [JsonPropertyName("structure")]
        public BookStructure? Structure { get; set; }


        /// <summary>
        /// Example used by Swagger
        /// </summary>
        internal override void FillExample()
        {
            base.FillExample();

            Subject = "How to build a plane at home";
            Keywords = "Security, Law, Risk, Finance, Material";

            Structure = new BookStructure()
            {
                Sections =
                [
                    new BookStructureSection()
                    {
                        Title = "Fundamentals of Standards and Regulations",
                        Index = 1,
                        Chapters =
                        [
                            new BookStructureChapter()
                            {
                                Title = "Global Standards",
                                RelatedContents = ["international law", "aviation certification"]
                            }
                        ]
                    }
                ]
            };
        }
    }
}
