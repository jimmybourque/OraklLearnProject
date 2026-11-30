using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Generator.Financial;
using JbtiEvolution.OraklLearn.Generator.Properties;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class BookStructureBuilder
    {
        private readonly ITracable _tracer;
        private readonly SystemSettings _systemSettings;
        private readonly IInferenceScopes _inference;
        private readonly IStorage _tracingStorage;
        private readonly SimpleCostCalculator _calculator;
        private readonly CancellationToken _cancellationToken;

        public States State { get; set; } = States.Pending;

        public BookStructureBuilder(ITracable tracer, SystemSettings systemSettings,
            IStorage tracingStorage, IStorage profileStorage,
            IInferenceScopes inference, string username, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(systemSettings);
            ArgumentNullException.ThrowIfNull(tracingStorage);
            ArgumentNullException.ThrowIfNull(inference);
            ArgumentNullException.ThrowIfNull(profileStorage);

            if (string.IsNullOrEmpty(username))
                throw new ArgumentNullException(nameof(username));

            _tracer = tracer;
            _systemSettings = systemSettings;
            _tracingStorage = tracingStorage;

            _inference = inference;
            _cancellationToken = cancellationToken;
            _calculator = new SimpleCostCalculator(_tracer, profileStorage, username);

            inference.TraceModels();
        }

        /// <summary>
        /// Create a book structure based on the subject and keywords.
        /// </summary>
        public bool Build(BookStructureTransaction transaction)
        {
            // Specify the cost name to use
            var fakeProfile = new CostingProfile();
            _calculator.CostName = nameof(fakeProfile.BookStructure);
            _calculator.Cost = transaction.Settings!.PresentedInvoice!.Cost;

            try
            {
                _tracer.TraceEvent(Severity.Information, SystemCodes.ProcessStructure, SystemCodesMessages.ProcessStructure);
                State = States.Running;

                if (!CanLanguageValid(transaction.Settings!.Language) ||
                    !_calculator.CanPreauthorized(transaction.Id))
                {
                    State = States.Error;
                    return false;
                }

                var errors = transaction.Settings.Valid();
                if (errors.Length > 0)
                {
                    foreach (var error in errors)
                        _tracer.TraceEvent(Severity.Error, error.Code, error.Message);

                    State = States.Error;
                    return false;
                }

                var promptLevel1 = PromptBuilder.BookStructure(transaction.Settings);

                if (!CanBuildStructureLevel2(transaction.Settings, promptLevel1, out BookStructure? structure) ||
                    !_calculator.CanClaim(transaction.Id, GetType()))
                {
                    State = States.Error;
                    return false;
                }

                transaction.Structure = structure;
                State = States.Completed;

                _tracer.TraceEvent(Severity.Information, SystemCodes.ProcessStructureSuccess,
                    SystemCodesMessages.ProcessStructureSuccess);

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ProcessStructureException, ex.Message);
                State = States.Error;
                return false;
            }
        }

        /// <summary>
        /// Create a book structure from a fragment of another book.
        /// </summary>
        public bool BuildDeeper(BookDeeperStructureTransaction transaction)
        {
            // Specify the cost name to use
            var fakeProfile = new CostingProfile();
            _calculator.CostName = nameof(fakeProfile.DeepStructure);
            _calculator.Cost = transaction.PresentedCost;

            try
            {
                _tracer.TraceEvent(Severity.Information, SystemCodes.ProcessDeeperStructure,
                    SystemCodesMessages.ProcessDeeperStructure);

                State = States.Running;

                if (!CanLanguageValid(transaction.Settings!.Language) ||
                    !_calculator.CanPreauthorized(transaction.Id))
                {
                    State = States.Error;
                    return false;
                }


                // Validate the parameters, ignoring validations for the subject and keywords that
                // will be newly generated.
                List<int> ignoreCodes = [
                    TypesCodes.Model_SubjectLengthViolation,
                    TypesCodes.Model_KeywordsLengthViolation
                ];

                var errors = transaction.Settings.Valid()
                    .Where(e => !ignoreCodes.Any(c => c == e.Code)).ToArray();

                if (errors.Length > 0)
                {
                    foreach (var error in errors)
                        _tracer.TraceEvent(Severity.Error, error.Code, error.Message);

                    State = States.Error;
                    return false;
                }

                if (!CanLoadStates(transaction.Settings.Bid, transaction.UserId, out Book? book))
                {
                    State = States.Error;
                    return false;
                }

                // Define the criteria for the new book
                BuildContentScope(transaction.Settings.Fragment, book!.Sections,
                    out string inclusionList, out string inclusionOneLiner,
                    out string exclusionList, out string exclusionOneLiner);


                if (!CanDefineSubject(inclusionList, exclusionList, out string? subject) ||
                    !CanDefineKeywords(inclusionList, exclusionList, out string? keywords))
                {
                    State = States.Error;
                    return false;
                }

                transaction.Settings.Subject = subject!;
                transaction.Settings.Keywords = keywords!;

                var promptLevel1 = PromptBuilder.DeeperStructure(transaction.Settings, inclusionList, exclusionList);

                if (!CanBuildStructureLevel2(transaction.Settings, promptLevel1, out BookStructure? structure) ||
                    !_calculator.CanClaim(transaction.Id, GetType()))
                {
                    State = States.Error;
                    return false;
                }

                transaction.Structure = structure;
                State = States.Completed;

                _tracer.TraceEvent(Severity.Information, SystemCodes.ProcessDeeperStructureSuccess,
                    SystemCodesMessages.ProcessDeeperStructureSuccess);

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ProcessDeeperStructureException, ex.Message);
                State = States.Error;
                return false;
            }
        }

        /// <summary>
        /// Generate the book's subject from section and chapter information.
        /// </summary>
        private bool CanDefineSubject(string inclusions, string exclusions, out string? subject)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanDefineSubject,
                SystemCodesMessages.CanDefineSubject);

            subject = null;
            var prompts = PromptBuilder.GenerateBookSuject(inclusions, exclusions);

            if (!RequestAI(prompts, out string? text))
                return false;

            subject = text;
            return true;
        }

        /// <summary>
        /// Generate the book subject from the section and chapter information.
        /// </summary>
        private bool CanDefineKeywords(string inclusions, string exclusions, out string? keywords)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanDefineKeywords,
                SystemCodesMessages.CanDefineKeywords);

            keywords = null;
            var prompts = PromptBuilder.GenerateBookKeywords(inclusions, exclusions);

            if (!RequestAI(prompts, out string? text))
                return false;

            keywords = text;
            return true;
        }

        private bool RequestAI(List<RequestRoleContent> prompts, out string? content)
        {
            var request = new RequestChat(_inference.LongContentChat.Model, prompts)
            {
                Count = 1,
                MaxTokens = _systemSettings.BookResumeTokens,
                Temperature = 0.5F,
                TopP = 0.1F,
                FrequencyPenalty = 1,
                PresencePenalty = 1
            };

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "CantDefineMethodName";

            (string? contentOut, IncomeUsage? usageOut) = _inference.LongContentChat
                .CompleteChat(request, methodName, _cancellationToken).GetAwaiter().GetResult();

            content = contentOut;
            return contentOut != null;
        }

        /// <summary>
        /// Create the level 1 structure:
        /// - Identify sections
        /// - Identify chapters
        /// </summary>
        private bool BuildStructureLevelExtended(List<RequestRoleContent> prompts, string? taskId, out BookStructure? level1)
        {
            level1 = null;

            RequestChat requestAi = new(_inference.LongContentChat.Model, prompts)
            {
                Temperature = 0.14F,
                TopP = 0.11F,
                PresencePenalty = 0,
                FrequencyPenalty = 0,
                MaxTokens = 3000
            };

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "BuildStructureLevel1";

            (string? response, var c) = _inference.LongContentChat
                .CompleteChat(requestAi, methodName, _cancellationToken).GetAwaiter().GetResult();

            if (response == null)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.PolicyViolationMissingJson2,
                    SystemCodesMessages.PolicyViolationMissingJson, taskId);
                return false;
            }


            // Creation of the return object
            var sections = DataTransform.BuildSections(response);
            level1 = new();
            int sectioni = 0;
            foreach (var section in sections)
                if (!string.IsNullOrWhiteSpace(section.Title) && section.Chapters?.Any() == true)
                {
                    sectioni++;
                    BookStructureSection rSection = new() { Title = section.Title, Index = sectioni };

                    foreach (var chapter in section.Chapters)
                        if (!string.IsNullOrWhiteSpace(chapter.Title))
                            rSection.Chapters.Add(new BookStructureChapter() { Title = chapter.Title });

                    if (rSection.Chapters.Count > 0)
                        level1.Sections.Add(rSection);
                }

            return true;
        }

        /// <summary>
        /// Identify the level 2 structure:
        /// - Review chapters
        /// - Identification of related topics
        /// </summary>
        private bool CanBuildStructureLevel2(BookSettings bookSettings, List<RequestRoleContent> promptLevel1,
            out BookStructure? structure)
        {
            structure = new();
            BookStructure? level1;


            // ----------------------------------------------
            // PHASE 1
            // ----------------------------------------------
            // Identify section and chapter titles

            _tracer.TraceEvent(Severity.Information, SystemCodes.BuildStructure,
                 SystemCodesMessages.BuildStructure);

            if (!BuildStructureLevelExtended(promptLevel1, null, out level1))
                return false;

            // > At this point, we have a Section/Chapter structure


            // ----------------------------------------------
            // PHASE 2
            // ----------------------------------------------
            // Extend the section/chapter structure to have more chapters per section.

            // -> We convert because the returned objects are not of type Section and Chapter.
            var sections = level1!.Sections
                    .Select(lev1s => new Section(lev1s.Title, lev1s.Index!.Value)
                    {
                        Chapters = lev1s.Chapters.Select(level1_c => new Chapter(level1_c.Title, 0)).ToList()
                    }).ToList();


            Random rndCount = new(DateTime.Now.Millisecond);

            // -> We request to have a subsection structure/chapters under each "section.
            foreach (var section in sections)
            {
                // Ignore the first/last (intro/concl) sections
                if (sections.First() == section || sections.Last() == section)
                {
                    structure.Sections.Add(new BookStructureSection()
                    {
                        Title = section.Title,
                        Index = section.Index,
                        Chapters = section!.Chapters.Select(level2_s => new BookStructureChapter()
                        {
                            Title = level2_s.Title
                        }).ToList()
                    });
                }
                else
                {
                    _tracer.TraceEvent(Severity.Information, SystemCodes.BuildStructureExtended,
                        SystemCodesMessages.BuildStructureExtended, section.TaskId);

                    // We identify what needs to be included in the section and what needs to be excluded.
                    // This will force having more suggested content.
                    BuildContentScope($"S{section.Index}", sections,
                        out string inclusionList, out string inclusionOneLiner,
                        out string exclusionList, out string exclusionOneLiner);

                    int chapterCount = _systemSettings.SynopsysCountMaxTokens;

                    // We allocate between chapterCount / 4 (+/- 1)
                    int avgCount = Math.Max(1, bookSettings.ChapterCount / 4);
                    int sectionCount = rndCount.Next(Math.Max(1, avgCount - 1), avgCount + 1);

                    // We generate the prompt with the prepared values
                    var promptLevel2 = PromptBuilder.BookStructureExtendChapterAndRelated(
                        bookSettings, chapterCount, sectionCount, inclusionList, exclusionList);

                    if (!BuildStructureLevelExtended(promptLevel2, section.TaskId, out BookStructure? level2))
                        return false;


                    // ----------------------------------------------
                    // PHASE 3
                    // ----------------------------------------------

                    // -> we thus obtain, section1/section2/chapter.
                    // -> we transform according to this:
                    //    section1 remains the section
                    //    section2 becomes the chapters
                    //    chapter becomes the related-contents
                    structure.Sections.Add(new BookStructureSection()
                    {
                        Title = section.Title,
                        Index = section.Index,
                        Chapters = level2!.Sections.Select(level2_s => new BookStructureChapter()
                        {
                            Title = level2_s.Title,
                            RelatedContents = level2_s.Chapters.Select(level2_c => level2_c.Title).ToList()
                        }).ToList()
                    });
                }
            }

            if (!CanRemoveIntroConclusion(structure))
                return false;

            if (_tracer.HasError)
                return false;

            return true;
        }

        /// <summary>
        /// Ensure that only one "introduction" and "conclusion" chapter is in the first and last 
        /// section. This is important because the AI takes it into account and it should have excluded 
        /// any book intro and conclusion in the other sections. Then, they are removed. They will be 
        /// reintroduced after the user has edited the structure.
        /// </summary>
        private bool CanRemoveIntroConclusion(BookStructure structure)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanAppendIntroConclusion,
                SystemCodesMessages.CanAppendIntroConclusion);

            if (!structure.Sections.First().Title.Contains(Templates.IntroductionLabel, StringComparison.CurrentCultureIgnoreCase))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.MissingIntroductionFromBookStructure,
                    SystemCodesMessages.MissingIntroductionFromBookStructure);
                return false;
            }

            if (!structure.Sections.Last().Title.Contains(Templates.ConclusionLabel, StringComparison.CurrentCultureIgnoreCase))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.MissingConclusionFromBookStructure,
                    SystemCodesMessages.MissingConclusionFromBookStructure);
                return false;
            }

            // Remove the introduction and conclusion
            structure.Sections.Remove(structure.Sections.First());
            structure.Sections.Remove(structure.Sections.Last());

            // Remove any chapter ending with the words 'introduction' or 'conclusion'
            foreach (var section in structure.Sections.ToList())
            {
                foreach (var chapter in section.Chapters.ToList())
                    if (chapter.Title.ToLower().EndsWith(Templates.IntroductionLabel.ToLower()) ||
                        chapter.Title.ToLower().EndsWith(Templates.ConclusionLabel.ToLower()))
                        section.Chapters.Remove(chapter);

                if (section.Chapters.Count == 0)
                    structure.Sections.Remove(section);
            }

            return true;
        }

        /// <summary>
        /// Based on the book fragment selected by the user, identify what is included and excluded 
        /// in order to generate a book that delves into the fragment. Everything in the selected 
        /// section or chapter will be included. Anything not included in the fragment and documented 
        /// in the reference book will be information to exclude in the new book.
        /// </summary>
        private void BuildContentScope(string fragment, List<Section> sections,
            out string inclusionList, out string inclusionOneLiner,
            out string exclusions, out string exclusionOneLiner)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.BookStructureScope,
                SystemCodesMessages.BookStructureScope);

            StringBuilder sbInclusionList = new();
            StringBuilder sbInclusionOneLiner = new();
            StringBuilder sbExclusions = new();
            StringBuilder sbExclusionOneLiner = new();

            foreach (Section s in sections)
            {
                string indexSection = $"S{s.Index}";

                // If the entire section is selected, include all its content
                if (fragment == indexSection)
                {
                    sbInclusionList.AppendLine($"{s.Index}. {s.Title} ");

                    string sep = sbInclusionOneLiner.Length == 0 ? "" : ", ";
                    sbInclusionOneLiner.Append($"{sep}{s.Title}");

                    foreach (Chapter c in s.Chapters)
                    {
                        sbInclusionOneLiner.Append($", {c.Title}");
                        sbInclusionList.AppendLine($"{s.Index}.{c.Index}. {c.Title} ");
                    }
                }

                // If the section is not included in the selection, exclude all its content
                else if (!fragment.StartsWith(indexSection))
                {
                    sbExclusions.AppendLine($"{s.Index}. {s.Title} ");

                    string sep = sbExclusionOneLiner.Length == 0 ? "" : ", ";
                    sbExclusionOneLiner.Append($"{sep}{s.Title}");

                    foreach (Chapter c in s.Chapters)
                    {
                        sbExclusionOneLiner.Append($", {c.Title}");
                        sbExclusions.AppendLine($"{s.Index}.{c.Index}. {c.Title} ");
                    }
                }

                // The section and a chapter have been selected:
                // - include the chapter and the section title
                // - exclude the content of the other chapters
                else
                {
                    if (fragment.StartsWith(indexSection))
                    {
                        sbInclusionList.AppendLine($"{s.Index}. {s.Title} ");

                        string sep = sbInclusionOneLiner.Length == 0 ? "" : ", ";
                        sbInclusionOneLiner.Append($"{sep}{s.Title}");
                    }

                    foreach (Chapter c in s.Chapters)
                    {
                        string indexChapter = $"S{s.Index}C{c.Index}";

                        if (indexChapter == fragment)
                        {
                            sbInclusionList.AppendLine($"{s.Index}.{c.Index}. {c.Title} ");

                            string sep = sbInclusionOneLiner.Length == 0 ? "" : ", ";
                            sbInclusionOneLiner.Append($", {c.Title}");
                        }
                        else
                        {
                            sbExclusions.AppendLine($"{s.Index}.{c.Index}. {c.Title} ");
                            sbExclusionOneLiner.Append($", {c.Title}");
                        }
                    }
                }
            }

            inclusionList = sbInclusionList.ToString();
            inclusionOneLiner = sbInclusionOneLiner.ToString();
            exclusions = sbExclusions.ToString();
            exclusionOneLiner = sbExclusionOneLiner.ToString();
        }

        /// <summary>
        /// Attempt to load the book trace content from storage.
        /// </summary>
        private bool CanLoadStates(Guid bid, string username, out Book? book)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.LoadBookStates,
                string.Format(SystemCodesMessages.LoadBookStates, bid));

            book = null;

            string uri = $"{bid}.json";
            string json = _tracingStorage.ReadJson(new LogTracer(), uri);

            var commonState = JsonTool.To<GenericTransaction>(json);

            if (commonState == null)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.BookGenerationTraceNotFound,
                   string.Format(SystemCodesMessages.BookGenerationTraceNotFound, bid));
                return false;
            }

            // Remove this condition if anyone can use a generated book
            // for another user.
            if (commonState!.UserId != username)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.BookGenerationTraceUnauthorized,
                    SystemCodesMessages.BookGenerationTraceUnauthorized);
                return false;
            }

            if (commonState.Schema == BookGenerationTransaction.SCHEMA)
                book = JsonTool.To<BookGenerationTransaction>(json)?.Books?.LastOrDefault()?.Book;
            else if (commonState.Schema == BookRegenerationTransaction.SCHEMA)
                book = JsonTool.To<BookRegenerationTransaction>(json)?.UserDefinedBook;

            if (book == null || commonState.State != States.Completed)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.BookGenerationMissingOrNotCompletedTrace,
                    SystemCodesMessages.BookGenerationMissingOrNotCompletedTrace);
                return false;
            }

            return true;
        }

        protected bool CanLanguageValid(string language)
        {
            if (!BookSettings.IsValidLanguage(language))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.UnsupportedLanguageCode,
                    string.Format(SystemCodesMessages.UnsupportedLanguageCode, language));
                return false;
            }

            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(language);
            return true;
        }
    }
}
