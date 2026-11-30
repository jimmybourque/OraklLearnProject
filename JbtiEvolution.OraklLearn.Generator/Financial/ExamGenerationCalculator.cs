using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Generator.Financial
{
    public class ExamGenerationCalculator(ITracable tracer, IStorage profileStorage, IStorage catalogStorage, string username,
        ExamSettings settings)
        : CreditClaimBase(tracer, profileStorage, username)
    {
        private readonly IStorage _catalogStorage = catalogStorage;
        public Book? Book { get; set; }

        public override bool IsValidInvoice(out int? total)
        {
            if (!CanLoadInitialBookContent())
            {
                total = null;
                return false;
            }

            int chapterCount = Book!.Sections.Sum(s => s.Chapters.Count);
            int questionCount = settings.Questions;

            // Calculates the number of credits per block of 25 chapters (round up)
            decimal chapterBlockCount = Math.Ceiling(settings.Questions / (decimal)25);

            // Calculates the total cost
            decimal subtotal = Math.Ceiling(CostingProfile!.ExamChapter * chapterCount) + Math.Ceiling(CostingProfile.Exam25Questions * chapterBlockCount);

            total = CostingProfile.GetChargedCredits(subtotal);
            return total == settings.PresentedCost;
        }

        /// <summary>
        /// Load the structure of the book in JSON.
        /// </summary>
        private bool CanLoadInitialBookContent()
        {
            Tracer.TraceEvent(Severity.Information, SystemCodes.ExamCanLoadBook, SystemCodesMessages.ExamCanLoadBook);

            try
            {
                string uri = $"{settings.Bid}.{ObjectExtensions.InitialMarkdown}";
                string json = _catalogStorage.ReadJson(Tracer, uri);

                Book = JsonTool.To<Book>(json);

                if (Book == null)
                {
                    Tracer.TraceEvent(Severity.Error, SystemCodes.ExamDeserializeJsonBookFailed2,
                        SystemCodesMessages.ExamDeserializeJsonBookFailed);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Tracer.TraceEvent(Severity.Error, SystemCodes.ExamCanLoadBookException, SystemCodesMessages.ExamCanLoadBookException);
                Tracer.TraceEvent(Severity.Error, SystemCodes.ExamCanLoadBookException, ex.Message);
                return false;
            }
        }
    }
}
