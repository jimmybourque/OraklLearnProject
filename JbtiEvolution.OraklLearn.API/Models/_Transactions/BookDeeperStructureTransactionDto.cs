using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class BookDeeperStructureTransactionDto : TransactionDto
    {
        public BookDeeperStructureTransactionDto() { }

        public BookDeeperStructureTransactionDto(BookDeeperStructureTransaction data)
            : base(data)
        {
            Structure = JsonTool.Clone(data.Structure);
        }

        [SwaggerSchema("The complete structure of the book that were generated.")]
        [JsonPropertyName("structure")]
        public BookStructure? Structure { get; set; }


        /// <summary>
        /// Example used by Swagger
        /// </summary>
        internal override void FillExample()
        {
            base.FillExample();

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
