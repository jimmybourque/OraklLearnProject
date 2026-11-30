using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public class BookRegenTransactionDtoExample : IExamplesProvider<BookRegenerationTransactionDto>
    {
        public BookRegenerationTransactionDto GetExamples()
        {
            return new()
            {

            };
        }
    }

    public class BookRegenerationRequestExample : IExamplesProvider<BookRegenerationRequest>
    {
        public BookRegenerationRequest GetExamples()
        {
            var data = new BookRegenerationRequest()
            {
                Settings = new()
                {
                    BookImageEnabled = true,
                    ChapterImageEnabled = false,
                    AudioEnabled = true,
                    Voice = "male",
                    PresentedInvoice = new Invoice()
                    {
                        Cost = 28,
                        Items =
                        [
                            new InvoiceItem()
                            {
                                Name = "SECTION-TEXT",
                                UnitQuantity = 2,
                                UnitCost = 0.3M,
                                UnitCostVerbosity = 0,
                                VerbosityLevel = 0,
                                Total = 0.6M
                            }
                        ]
                    }
                },
                Book = new BookEditorDtoExample().GetExamples()
            };

            return data;
        }
    }
}
