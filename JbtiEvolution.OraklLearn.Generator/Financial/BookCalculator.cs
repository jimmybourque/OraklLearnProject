using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Generator.Financial
{
    public class BookCalculator : CreditClaimBase
    {
        private decimal _total = 0;
        private readonly BookSettings _settings;

        public List<InvoiceItem> Items { get; private set; } = new List<InvoiceItem>();
        public bool TextEnabled { get; set; } = true;

        public BookCalculator(ITracable tracer, IStorage profileStorage, BookSettings settings,
            string username)
            : base(tracer, profileStorage, username)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public override void Reset()
        {
            base.Reset();
            _total = 0;
        }

        public override bool IsValidInvoice(out int? total)
        {
            total = 0;

            if (_settings.BookImageEnabled)
            {
                string systemName = "BOOK-IMAGE";

                _total += CostingProfile!.ImageBook;

                var localItem = new InvoiceItem(systemName, 1, CostingProfile.ImageBook, CostingProfile.ImageBook);
                Items.Add(localItem);

                if (!ValidateVeracity(systemName, localItem))
                    return false;
            }

            if (CalculateSectionsCost() && CalculateChaptersCost())
            {
                total = CostingProfile!.GetChargedCredits(_total);
                return total == _settings.PresentedInvoice!.Cost;
            }

            return false;
        }

        private bool CalculateSectionsCost()
        {
            int sectionCount = _settings.Sections!.Count;

            // Section text
            if (TextEnabled)
            {
                const string systemName = "SECTION-TEXT";

                decimal itemCost = sectionCount * CostingProfile!.SectionText;
                _total += itemCost;

                var localItem = new InvoiceItem(systemName, sectionCount, CostingProfile.SectionText, itemCost);
                Items.Add(localItem);

                if (!ValidateVeracity(systemName, localItem))
                    return false;
            }

            // Audio
            if (_settings.AudioEnabled)
            {
                const string systemName = "SECTION-AUDIO";

                decimal itemCost = sectionCount * CostingProfile.SectionAudio;
                _total += itemCost;

                var localItem = new InvoiceItem(systemName, sectionCount, CostingProfile.SectionAudio, itemCost);
                Items.Add(localItem);

                if (!ValidateVeracity(systemName, localItem))
                    return false;
            }

            if (_settings.QuizEnabled)
            {
                const string systemName = "SECTION-QUIZ";

                decimal itemCost = sectionCount * CostingProfile.SectionQuiz;
                _total += itemCost;

                var localItem = new InvoiceItem(systemName, sectionCount, CostingProfile.SectionQuiz, itemCost);
                Items.Add(localItem);

                if (!ValidateVeracity(systemName, localItem))
                    return false;
            }

            return true;
        }

        private bool CalculateChaptersCost()
        {
            int chaptercount = _settings.Sections!.Sum(s => s.Chapters?.Count ?? 0);

            // Chapter content
            if (TextEnabled)
            {
                string systemName = "CHAPTER-TEXT";

                decimal itemCost = chaptercount * (CostingProfile!.ChapterTextBase + ((_settings.Verbosity - 1) * CostingProfile.ChapterTextLevel));
                _total += itemCost;

                var localItem = new InvoiceItem(systemName, chaptercount, CostingProfile.ChapterTextBase,
                    _settings.Verbosity, CostingProfile.ChapterTextLevel, itemCost);
                Items.Add(localItem);

                if (!ValidateVeracity(systemName, localItem))
                    return false;
            }

            // Audio
            if (_settings.AudioEnabled)
            {
                const string systemName = "CHAPTER-AUDIO";

                decimal itemCost = chaptercount * (CostingProfile.ChapterAudioBase + ((_settings.Verbosity - 1) * CostingProfile.ChapterAudioLevel));
                _total += itemCost;

                var localItem = new InvoiceItem(systemName, chaptercount,
                    CostingProfile.ChapterAudioBase, _settings.Verbosity, CostingProfile.ChapterAudioLevel, itemCost);

                Items.Add(localItem);

                if (!ValidateVeracity(systemName, localItem))
                    return false;
            }


            // Image
            if (_settings.ChapterImageEnabled)
            {
                const string systemName = "CHAPTER-IMAGE";

                decimal itemCost = chaptercount * CostingProfile.ChapterImage;
                _total += itemCost;

                var localItem = new InvoiceItem(systemName, chaptercount, CostingProfile.ChapterImage, itemCost);
                Items.Add(localItem);

                if (!ValidateVeracity(systemName, localItem))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Search for the generated local item and compare it with the one from the client app side.
        /// </summary>
        private bool ValidateVeracity(string systemName, InvoiceItem localItem)
        {
            var presentedItem = _settings.PresentedInvoice!.Items.FirstOrDefault(item => item.Name.Equals(systemName));

            if (presentedItem == null)
                return false;

            return JsonTool.From(localItem).Equals(JsonTool.From(presentedItem));
        }
    }
}
