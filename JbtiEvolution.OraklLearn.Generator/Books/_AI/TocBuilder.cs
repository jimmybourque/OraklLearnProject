using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Net.Mime;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    /// <summary>
    /// TOC = Table Of Content builder
    /// </summary>
    internal class TocBuilder
    {
        private readonly BookSettings _bookSettings;
        private readonly ITracable _tracer;


        public TocBuilder(BookSettings bookSettings, ITracable tracer)
        {
            ArgumentNullException.ThrowIfNull(bookSettings);
            ArgumentNullException.ThrowIfNull(tracer);

            _bookSettings = bookSettings;
            _tracer = tracer;
        }


        /// <summary>
        /// Determines whether the book structure can be prepared based on the user-defined sections. 
        /// </summary>
        public bool CanPrepareBookStructure(Book book)
        {
            List<Section> sections = [];

            if (_bookSettings.Sections?.Any(s => s.Chapters.Count != 0) == false)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.AtLeastOneSectionMustBeDefined,
                    SystemCodesMessages.AtLeastOneSectionMustBeDefined);
                return false;
            }

            if (!CanMapUserDefinedBookStructure(ref sections))
                return false;

            if (!CanAppendIntroConclusion(ref sections))
                return false;

            book.Sections = sections;
            return true;
        }


        /// <summary>
        /// Construct the book structure according to the user's defined specifications.
        /// </summary>
        private bool CanMapUserDefinedBookStructure(ref List<Section> sections)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.MappingUserDefinedBookStructure,
                SystemCodesMessages.MappingUserDefinedBookStructure);

            int sectionIndex = 0;
            int chapterIndex = 0;

            foreach (var userSection in _bookSettings.Sections!)
            {
                sectionIndex++;

                Section section = new(userSection.Title, sectionIndex);

                foreach (var userChapter in userSection.Chapters)
                {
                    chapterIndex++;
                    section.Chapters.Add(new Chapter(userChapter.Title, chapterIndex) { RelatedContents = userChapter.RelatedContents });
                }

                if (section.Chapters.Count > 0)
                    sections.Add(section);
                else
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.MappingUserDefinedBookStructureMissingChapter,
                        SystemCodesMessages.MappingUserDefinedBookStructureMissingChapter);
                    return false;
                }
            }

            if (sections.Count == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.MappingUserDefinedBookStructureMissingSection,
                    SystemCodesMessages.MappingUserDefinedBookStructureMissingSection);
                return false;
            }

            return true;
        }


        /// <summary>s
        /// Ensure that introduction and conclusion sections are defined.
        /// </summary>
        private bool CanAppendIntroConclusion(ref List<Section> sections)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanAppendIntroConclusion,
                SystemCodesMessages.CanAppendIntroConclusion);

            if (sections.Count == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.MappingUserDefinedBookStructureMissingSection,
                    SystemCodesMessages.MappingUserDefinedBookStructureMissingSection);
                return false;
            }

            if (sections.Any(section => section is null || section.Chapters is null || section.Chapters.Count == 0))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.MappingUserDefinedBookStructureMissingChapter,
                    SystemCodesMessages.MappingUserDefinedBookStructureMissingChapter);
                return false;
            }

            if (sections[0].Title?.Contains("introduction", StringComparison.CurrentCultureIgnoreCase) == true)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.MissingIntroductionFromBookStructure,
                    SystemCodesMessages.MissingIntroductionFromBookStructure);
                return false;
            }

            List<Section> structure = sections;

            Section introduction = new("Introduction", 0);
            introduction.Chapters.Add(new Chapter("Introduction", 1));
            sections.Insert(0, introduction);

            if (sections[^1].Title?.Contains("conclusion", StringComparison.CurrentCultureIgnoreCase) == true)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.MissingConclusionFromBookStructure,
                    SystemCodesMessages.MissingConclusionFromBookStructure);
                return false;
            }

            Section conclusion = new("Conclusion", 0);
            conclusion.Chapters.Add(new Chapter("Conclusion", 1));
            sections.Add(conclusion);

            // For the introduction and conclusion, add each section title to relatedContents
            IEnumerable<Section> contentSections = sections.Skip(1).SkipLast(1);

            foreach (Section section in contentSections)
            {
                introduction.Chapters[0].RelatedContents.Add(section.Title);
                conclusion.Chapters[0].RelatedContents.Add(section.Title);
            }

            // Rebuild the section index
            EnsureBookIndexes(sections);
            return true;
        }


        /// <summary>
        /// Apply a sequential index to the book's sections and chapters.
        /// </summary>
        private static void EnsureBookIndexes(List<Section> sections)
        {
            int isection = -1;
            int ichapter = -1;

            foreach (var section in sections)
            {
                isection++;
                section.Index = isection;

                foreach (var chapter in section.Chapters)
                {
                    ichapter++;
                    chapter.Index = ichapter;

                }
            }
        }
    }
}
