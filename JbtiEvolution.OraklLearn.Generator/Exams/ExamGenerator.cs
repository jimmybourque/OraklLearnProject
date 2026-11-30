using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Generator.Financial;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Generator.Exams
{
    public class ExamGenerator
    {
        private class DistributionRatios : Dictionary<string, int>;

        private class QuestionSection
        {
            public required Section Section { get; set; }
            public List<ExamQuestion> Questions { get; set; } = [];
        }

        private readonly ITracable _tracer;
        private readonly SystemSettings _systemSettings;
        private readonly ExamSettings _examSettings;
        private readonly ExamQuestionGenerator _questionGenerator;
        private readonly IStorage _catalogStorage;
        private readonly IStorage _profileStorage;
        private readonly Random _randomizer = new(DateTime.Now.Millisecond);
        private Book? _book;
        private List<QuestionSection>? _contentsections;
        private QuestionKindDistribution? _distribution;
        private readonly List<ExamQuestion> _removedQuestions = [];
        private readonly string _username;
        private readonly IPricingCalculable _calculator;

        public Exam? Exam { get; private set; }

        public IStorageReference? HtmlExamReference { get; private set; } = null;
        public States State { get; set; } = States.Pending;
        public string? BookTitle { get; private set; }

        public ExamGenerator(ExamSettings examSettings, SystemSettings systemSettings, IInferenceScopes inference,
            ITracable tracer, IStorage catalogStorage, IStorage profileStorage, string username,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(examSettings);
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(systemSettings);
            ArgumentNullException.ThrowIfNull(catalogStorage);
            ArgumentNullException.ThrowIfNull(profileStorage);
            ArgumentNullException.ThrowIfNull(inference);

            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentNullException(username);

            _examSettings = examSettings;
            _tracer = tracer;
            _systemSettings = systemSettings;
            _catalogStorage = catalogStorage;
            _profileStorage = profileStorage;
            _username = username;

            _questionGenerator = new ExamQuestionGenerator(_tracer, systemSettings, examSettings, inference,
                cancellationToken);

            _calculator = new ExamGenerationCalculator(_tracer, _profileStorage, _catalogStorage, _username, _examSettings);

            inference.TraceModels();
        }

        /// <summary>
        /// Create a book structure from the subject and keywords.
        /// </summary>
        public bool Process(Guid jobId)
        {
            try
            {
                _tracer.TraceEvent(Severity.Information, SystemCodes.ProcessExam,
                    SystemCodesMessages.ProcessExam);

                State = States.Running;

                if (!CanLoadInitialBookContent()
                    || !_calculator.CanPreauthorized(jobId)
                    || !CanPresetValues()
                    || !CanProcessSections(out List<ExamQuestion>? questions)
                    || !CanRandomQuestionsAndAnswers(ref questions!))
                {
                    State = States.Error;
                    return false;
                }

                IndexQuestions(questions);


                Exam = new()
                {
                    Eid = jobId,
                    Bid = _examSettings.Bid,
                    Questions = questions!,
                    Title = _book!.Title ?? "n/d",
                    Scores = _examSettings.GetScores(_systemSettings.Exam.Scores),
                    Date = DateTime.Now,
                    CountdownOption = _examSettings.CountdownOption,
                    CountdownMinutes = _examSettings.Countdown.HasValue ? _examSettings.Countdown.Value : 0,
                    Language = _examSettings.Language
                };

                if (!CanPublishExam(Exam!))
                    return false;


                // Add the book and deduct the credits from the user profile
                if (!CanClaim(jobId))
                    return false;

                State = States.Completed;

                _tracer.TraceEvent(Severity.Information, SystemCodes.ProcessExamSuccess,
                    SystemCodesMessages.ProcessExamSuccess);

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ProcessExamException, ex.Message);

                if (ex.InnerException != null)
                    _tracer.TraceEvent(Severity.Error, SystemCodes.ProcessExamException, ex.InnerException.Message);

                State = States.Error;
                return false;
            }
        }

        /// <summary>
        /// Number the questions starting from 1.
        /// </summary>
        private static void IndexQuestions(List<ExamQuestion> questions)
        {
            int index = 0;

            questions.ForEach(q =>
            {
                index++;
                q.Index = index;
                q.ETag = Guid.NewGuid().ToString("N");

                if (q.KindEnum == ExamQuestionTypes.MatrixCategory && q.References != null)
                {
                    q.ReferencesETag = q.References
                        .Select(reference => new ExamQuestionReference
                        {
                            ETag = Guid.NewGuid().ToString("N"),
                            Value = reference
                        })
                        .ToList();
                }

                int ai = 0;
                q.Answers?.ForEach(ans =>
                {
                    ai++;
                    ans.Index = ai;
                    ans.ETag = Guid.NewGuid().ToString("N");
                });
            });
        }

        /// <summary>
        /// Update the user profile. Add the reference to the generated exam in the profile.
        /// </summary>
        private bool CanClaim(Guid jobId)
        {
            UserContent entry = new()
            {
                Title = _book!.Title ?? "N/D",
                Bid = jobId,
                Created = DateTime.Now,
                Kind = ContentKinds.Exam
            };

            return _calculator.CanClaim(jobId, GetType(), entry);
        }

        /// <summary>
        /// Publish the exam in JSON format to the public storage account
        /// </summary>
        private bool CanPublishExam(Exam exam)
        {
            try
            {
                _tracer.TraceEvent(Severity.Information, SystemCodes.PublishingExam, SystemCodesMessages.PublishingExam);

                string json = JsonTool.From(Exam);
                var reference = _catalogStorage.WriteJson(_tracer, $"{exam.Eid.ToString().ToLower()}.{ObjectExtensions.ExamJson}", json);

                if (reference == null)
                    return false;

                _tracer.TraceEvent(Severity.Information, SystemCodes.PublishingExamUrl, reference.Id);

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.CanPublishExamException,
                    SystemCodesMessages.CanPublishExamException);

                _tracer.TraceEvent(Severity.Error, SystemCodes.CanPublishExamException, ex.Message);

                return false;
            }
        }

        /// <summary>
        /// Consolidate all the generated questions.
        /// - The questions are shuffled
        /// - The answers are shuffled to randomly position the correct answer among the choices.
        /// </summary>
        private bool CanRandomQuestionsAndAnswers(ref List<ExamQuestion> questions)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.RandomQuestionsAndAnswers,
                SystemCodesMessages.RandomQuestionsAndAnswers);

            try
            {
                // Random a lot of times! Ensures a best mix up,
                for (int loop = 0; loop < 40; loop++)
                {
                    List<ExamQuestion> original = new(questions);
                    questions.Clear();

                    // Shuffle the order of questions across all chapters
                    int[] indexes = Helpers.RandomValues(original.Count);

                    for (int i = 0; i < indexes.Length; i++)
                        questions.Add(original[indexes[i]]);


                    // Shuffle the order of answers for each question
                    foreach (var question in questions)
                    {
                        if (question.KindEnum == ExamQuestionTypes.WordBox)
                            continue;

                        if (question.Answers.Count > 0)
                        {
                            var originalAnswers = question.Answers;
                            question.Answers = [];

                            indexes = Helpers.RandomValues(originalAnswers.Count);

                            for (int i = 0; i < indexes.Length; i++)
                                question.Answers.Add(originalAnswers[indexes[i]]);
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.RandomQuestionsAndAnswersException,
                    SystemCodesMessages.RandomQuestionsAndAnswersException);

                _tracer.TraceEvent(Severity.Error, SystemCodes.RandomQuestionsAndAnswersException, ex.Message);

                return false;
            }
        }

        /// <summary>
        /// Load the book structure with the initial content in Markdown format.
        /// </summary>
        private bool CanLoadInitialBookContent()
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanLoadInitialBookContent, SystemCodesMessages.CanLoadInitialBookContent);

            try
            {
                string uri = $"{_examSettings.Bid}.{ObjectExtensions.InitialMarkdown}";
                string json = _catalogStorage.ReadJson(_tracer, uri);

                _book = JsonTool.To<Book>(json);

                if (_book == null)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.ExamDeserializeJsonBookFailed1,
                        SystemCodesMessages.ExamDeserializeJsonBookFailed);
                    return false;
                }

                BookTitle = _book.Title;
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.CanLoadInitialBookContentException,
                    SystemCodesMessages.CanLoadInitialBookContentException);

                _tracer.TraceEvent(Severity.Error, SystemCodes.CanLoadInitialBookContentException, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Process one section at a time. Questions from all chapters of a section are
        /// generated before starting the next section.
        /// </summary>
        private bool CanProcessSections(out List<ExamQuestion>? questions)
        {
            foreach (QuestionSection qs in _contentsections!)
            {
                _tracer.TraceEvent(Severity.Information, SystemCodes.CanProcessSections,
                    SystemCodesMessages.CanProcessSections, qs.Section.TaskId);

                QuestionSection localQs = qs;

                Task<bool>[] tasks = qs.Section.Chapters.Select(chapter =>
                    Task.Run(() => CanGenerateChapterQuestions(chapter, localQs))).ToArray();

                Task.WaitAll(tasks);

                if (!tasks.All(t => t.Result))
                {
                    questions = null;
                    return false;
                }
            }

            List<ExamQuestion> mergedQuestions = [];
            _contentsections!.ForEach(s => mergedQuestions.AddRange(s.Questions));


            // When necessary, if there is a total shortage of questions to reach the requested quantity;
            // - Add the missing questions (randomly) from those that were generated 
            //   during the chapter-by-chapter generation.
            while (_removedQuestions.Count > 0 && mergedQuestions.Count < _examSettings.Questions)
            {
                int index = _randomizer.Next(_removedQuestions.Count);
                mergedQuestions.Add(_removedQuestions[index]);
                _removedQuestions.RemoveAt(index);
            }

            // When necessary, if more questions are generated than the requested quantity;
            // - Remove the excess questions (randomly).
            while (mergedQuestions.Count > _examSettings.Questions)
                mergedQuestions.RemoveAt(_randomizer.Next(mergedQuestions.Count));

            // When necessary, if more questions are generated than the requested quantity;
            // - Remove the excess questions (randomly).
            if (mergedQuestions.Count != _examSettings.Questions)
                _tracer.TraceEvent(Severity.Information, SystemCodes.ExamExpectedQuestionCountFailed,
                    string.Format(SystemCodesMessages.ExamExpectedQuestionCountFailed,
                        _examSettings.Questions, mergedQuestions.Count));

            // Should not occur because at least one content section is required
            questions = mergedQuestions;
            return true;
        }

        /// <summary>
        /// Generate questions related to the chapter's content.
        /// </summary>
        private bool CanGenerateChapterQuestions(Chapter chapter, QuestionSection questionSection)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.CanGenerateChapterQuestions,
                SystemCodesMessages.CanGenerateChapterQuestions, chapter.TaskId);

            QuestionKindDistribution distribution = GenerateRandomStats(chapter);

            try
            {
                if (!CanGenerateQuestions(chapter, distribution, out Exam exam))
                    return false;

                int originalCount = exam.Questions.Count;
                if (originalCount == 0)
                {
                    _tracer.TraceEvent(Severity.Error,
                        SystemCodes.ExamMinimumQuestionCountViolation2,
                        string.Format(SystemCodesMessages.ExamMinimumQuestionCountViolation,
                            0, 0, _systemSettings.PercentToleranceQuestionCount),
                        chapter.TaskId);
                    return false;
                }

                // Shuffle the questions
                int[] counts = Helpers.RandomValues(exam.Questions.Count);
                List<ExamQuestion> backupQuestion = exam.Questions;
                exam.Questions = [];
                for (int i = 0; i < counts.Length; i++)
                    exam.Questions.Add(backupQuestion[counts[i]]);


                var backup = exam.Questions;

                // 1. Remove questions that do not meet the expected structural criteria
                exam.Questions = exam.Questions.Where(q => q.IsValid()).ToList();


                int validatedCount = exam.Questions.Count;

                // 2. Provide the section and chapter references for the question.
                // It is important to do this before removing the excess questions because the
                // excess questions may be reused at the end of processing to compensate for the total
                // number of exam questions, if there are any missing.
                foreach (var question in exam.Questions)
                {
                    question.SectionIndex = questionSection.Section.Index;
                    question.SectionName = questionSection.Section.Title;
                    question.ChapterIndex = chapter.Index;
                    question.ChapterName = chapter.Title;
                }

                // 3. Randomly remove the number of questions exceeding the expected quantity.
                // - Reminder: the quantity was requested with deviation.
                // - Therefore, rejected questions are tolerated.
                while (exam.Questions.Count > distribution.ChapQuestionsCount)
                {
                    int index = _randomizer.Next(exam.Questions.Count);
                    _removedQuestions.Add(exam.Questions.ElementAt(index));
                    exam.Questions.RemoveAt(index);
                }


                // 4. The tolerated loss ratio is evaluated from the structurally compliant questions
                //    counted before trimming the intentional overproduction.

                if (validatedCount == 0)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.ExamMinimumQuestionCountViolation1,
                        string.Format(SystemCodesMessages.ExamMinimumQuestionCountViolation,
                            0, originalCount, _systemSettings.PercentToleranceQuestionCount),
                        chapter.TaskId);
                    return false;
                }

                int yield = 100 - (int)Math.Truncate(validatedCount / (decimal)originalCount * 100);

                if (originalCount != validatedCount)
                    _tracer.TraceEvent(Severity.Information, SystemCodes.ExamExistingNonConformQuestion,
                       SystemCodesMessages.ExamExistingNonConformQuestion, chapter.TaskId);

                if (yield > _systemSettings.PercentToleranceQuestionCount)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.ExamMinimumQuestionCountViolation3,
                        string.Format(SystemCodesMessages.ExamMinimumQuestionCountViolation,
                            validatedCount, originalCount, _systemSettings.PercentToleranceQuestionCount),
                       chapter.TaskId);
                    return false;
                }

                lock (questionSection)
                    questionSection.Questions.AddRange(exam.Questions);

                return true;
            }
            catch (JsonException ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamJsonException,
                    SystemCodesMessages.ExamJsonException, chapter.TaskId);

                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamJsonException, ex.Message, chapter.TaskId);
                return false;
            }
        }

        private bool CanGenerateQuestions(Chapter chapter, QuestionKindDistribution distribution, out Exam exam)
        {
            List<Task<bool>> tasks = [];
            exam = new();

            // Generate questions of types yesno, choices, select, and text
            Exam? examMixed = null;
            int mixedCount = distribution.GetWorkingKind(QuestionKinds.Choices)
                                + distribution.GetWorkingKind(QuestionKinds.YesNo)
                                + distribution.GetWorkingKind(QuestionKinds.Text)
                                + distribution.GetWorkingKind(QuestionKinds.Select);

            if (mixedCount > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateMixedQuestions(distribution, chapter, out examMixed)));

            // Generate questions of type wordbox
            Exam? examWordBox = null;
            if (distribution.GetWorkingKind(QuestionKinds.WordBox) > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateWordBox(distribution, chapter, out examWordBox)));

            // Generate questions of type find-error
            Exam? examFindError = null;
            if (distribution.GetWorkingKind(QuestionKinds.FindError) > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateFindError(distribution, chapter, out examFindError)));

            // Generate a question of type causes-effects (line-link)
            Exam? examLineLink = null;
            if (distribution.GetWorkingKind(QuestionKinds.LineLink) > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateLineLink(distribution, chapter, out examLineLink)));

            // Generate a question of type matrix-categories
            Exam? examMatrixCategories = null;
            if (distribution.GetWorkingKind(QuestionKinds.MatrixCategory) > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateMatrixCategories(distribution, chapter, out examMatrixCategories)));

            // Generate a question of type flow
            Exam? examFlow = null;
            if (distribution.GetWorkingKind(QuestionKinds.Flow) > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateFlow(distribution, chapter, out examFlow)));

            // Generate a question of type flow
            Exam? examScrambled = null;
            if (distribution.GetWorkingKind(QuestionKinds.Scrambled) > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateScrambled(distribution, chapter, out examScrambled)));

            // Generate a question of type find the odd one out
            Exam? examIntruder = null;
            if (distribution.GetWorkingKind(QuestionKinds.Intruder) > 0)
                tasks.Add(Task.Run(() => _questionGenerator.CanCreateIntruder(distribution, chapter, out examIntruder)));


            // Wait for the tasks to complete and interrupt if any of them succeed.
            Task.WaitAll([.. tasks]);
            if (tasks.All(t => !t.Result)) return false;


            if (examMixed?.Questions.Count > 0) exam.Questions.AddRange(examMixed.Questions);
            if (examWordBox?.Questions.Count > 0) exam.Questions.AddRange(examWordBox.Questions);
            if (examFindError?.Questions.Count > 0) exam.Questions.AddRange(examFindError.Questions);
            if (examLineLink?.Questions.Count > 0) exam.Questions.AddRange(examLineLink.Questions);
            if (examMatrixCategories?.Questions.Count > 0) exam.Questions.AddRange(examMatrixCategories.Questions);
            if (examFlow?.Questions.Count > 0) exam.Questions.AddRange(examFlow.Questions);
            if (examScrambled?.Questions.Count > 0) exam.Questions.AddRange(examScrambled.Questions);
            if (examIntruder?.Questions.Count > 0) exam.Questions.AddRange(examIntruder.Questions);

            return true;
        }

        public static string ReplaceFirstOccurrence(string source, string oldValue, string newValue)
        {
            int index = source.IndexOf(oldValue);

            if (index < 0)
                return source;

            // Replace the first occurrence
            return string.Concat(source.AsSpan(0, index), newValue, source.AsSpan(index + oldValue.Length));
        }

        /// <summary>
        /// Reset the base values calculated according to distribution ratios. It is highly likely that 
        /// rounding to whole numbers results in a total different from the expected total per chapter. 
        /// Thus, the missing units are randomly distributed  to reach the total per chapter that was 
        /// determined.
        ///
        /// Randomly distributing at the start of processing each chapter ensures that the missing units 
        /// are distributed among the enabled question types.
        /// </summary>
        private QuestionKindDistribution GenerateRandomStats(Chapter chapter)
        {
            QuestionKindDistribution distribution = _distribution!.Clone();

            // If values need to be randomly distributed to the enabled question types
            if (distribution.RandomCount > 0)
            {
                int units = distribution.RandomCount;
                while (units > 0)
                {
                    QuestionKindCount[] distrib = distribution.Kinds.Where(k => k.IsEnabled).ToArray();
                    int index = _randomizer.Next(distrib.Length);

                    // Adjustment
                    distrib[index].Count += 1;
                    units -= 1;
                }
            }

            LogDistribution(distribution, chapter.TaskId);
            return distribution;
        }

        /// <summary>
        /// Initialize the context values for book processing.
        /// </summary>
        private bool CanPresetValues()
        {
            // Removal of the introduction and conclusion
            _contentsections = _book!.Sections
                .Take(new Range(1, _book.Sections.Count - 1))
                .Select(s => new QuestionSection() { Section = s })
                .ToList();

            if (!CanCalculateDistribution(_contentsections))
                return false;

            return true;
        }

        private void LogDistribution(QuestionKindDistribution distribution, string? taskId = null)
        {
            int total = distribution.Kinds.Sum(d => d.Count.GetValueOrDefault());

            StringBuilder sb = new($"exp={distribution.ChapQuestionsCount}, val={total}");

            distribution.Kinds.ForEach(k =>
                {
                    string flag = k.IsEnabled ? "O" : "N";
                    sb.Append($", {k.Key}={k.Count.GetValueOrDefault()}|{flag}");
                });

            _tracer.TraceEvent(Severity.Information, SystemCodes.QuestionDistributionValues,
                string.Format(SystemCodesMessages.QuestionDistributionValues, sb), taskId);
        }

        /// <summary>
        /// Calculate the distribution of the number of questions per chapter based on the question types
        /// enabled by the user. In the calculation, add a positive margin to tolerate malformed questions 
        /// in return.
        /// </summary>
        private bool CanCalculateDistribution(List<QuestionSection> questionSection)
        {
            _distribution = new();

            int totalQuestions = _examSettings.Questions;
            int chapterCount = questionSection.Sum(qs => qs.Section.Chapters.Count);

            if (questionSection.Count == 0 || chapterCount == 0)
                throw new DivideByZeroException("ChapterCount - introduction - conclusion = 0");


            // Allocate a margin of +n additional questions [positive deviation]. Sometimes the AI does not
            // return all questions while respecting the rules defined in the prompt. Once returned by the
            // AI, there will be filtering of valid questions, and it will be limited to ChapQuestionsCount.
            _distribution.ChapQuestionsCountDeviation = totalQuestions / chapterCount + 2;

            // > Number of well-formed questions retained in the end.
            //   The minimum number is 1 question per chapter.
            _distribution.ChapQuestionsCount = Math.Max(1, totalQuestions / chapterCount);

            BuildWeightingList();


            // At least two filters must be active
            const int MIN_ACTIVE_COUNT = 2;
            if (_distribution.Kinds.Where(b => b.IsEnabled).Count() < MIN_ACTIVE_COUNT)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamMinActiveQuestionKindsViolation,
                   string.Format(SystemCodesMessages.ExamMinActiveQuestionKindsViolation, MIN_ACTIVE_COUNT));
                return false;
            }


            // The distribution by question types takes the value with positive deviation.
            DistributionRatios ratios = GetRatios(_distribution.ChapQuestionsCountDeviation);
            ApplyDistribution(ratios, _distribution.ChapQuestionsCountDeviation);

            return true;
        }

        /// <summary>
        /// Construct the list of answer weights by question type according to the values 
        /// defined by the user.
        /// </summary>
        private void BuildWeightingList()
        {
            // Get all properties of the ExamSettings class and enum values
            string[] questionKinds = Enum.GetNames(typeof(ExamQuestionTypes));
            var examSettingsProperties = typeof(ExamSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var kind in questionKinds)
            {
                if (kind == "Undefined")
                    continue;

                // Find the corresponding property by convention
                var propertyName = $"{kind}Weighting";
                var property = examSettingsProperties.FirstOrDefault(p => p.Name == propertyName);

                if (property == null)
                    throw new Exception($"Internal error: {propertyName} can not be found");

                int? value = (int?)property.GetValue(_examSettings);

                _distribution!.Kinds.Add(new QuestionKindCount(kind.ToLower(), value.HasValue)
                {
                    Count = value.GetValueOrDefault()
                });
            }
        }

        /// <summary>
        /// Distribute the number of questions according to the types activated in the filter and 
        /// according to the distribution ratios by type. Identify the quantity that could not be 
        /// distributed.
        /// </summary>
        private void ApplyDistribution(DistributionRatios ratios, int count)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.ApplyDistribution, SystemCodesMessages.ApplyDistribution);

            // Distribute the number of questions for the active types in the filter
            var filtered = _distribution!.Kinds.Where(k => k.IsEnabled).ToList();

            int totalRatio = filtered.Sum(k => ratios[k.Key]);

            filtered.ForEach(kind =>
                {
                    int ratio = ratios.First(r => r.Key.Equals(kind.Key)).Value;
                    kind.Count = (int)Math.Truncate(count * (ratio / (decimal)totalRatio));
                });

            // If there is an undistributed quantity due to decimals, adjust the last elements
            // which are generally smaller in percentage.
            int sum = filtered.Sum(kind => kind.Count.GetValueOrDefault());
            int variation = count - sum;

            if (variation < 0)
                variation = 0;

            if (variation > 0)
            {
                _distribution.RandomCount = variation;
                _tracer.TraceEvent(Severity.Information, SystemCodes.ApplyDistributionVariationDetected,
                      string.Format(SystemCodesMessages.ApplyDistributionVariationDetected, variation));
            }
        }

        /// <summary>
        /// Gets a percentage distribution of questions according to the expected number per chapter.
        /// </summary>
        private static DistributionRatios GetRatios(int count)
        {
            DistributionRatios ratios;

            if (count > 20)
                ratios = new() {
                    { QuestionKinds.Select, 26 }, { QuestionKinds.Choices, 21 }, { QuestionKinds.YesNo, 20 },
                    { QuestionKinds.Text, 10 }, { QuestionKinds.WordBox, 11 }, { QuestionKinds.FindError, 12 },
                    { QuestionKinds.LineLink, 4 }, { QuestionKinds.MatrixCategory, 1 }, { QuestionKinds.Flow, 1 },
                    { QuestionKinds.Scrambled, 1 }, { QuestionKinds.Intruder, 1 }
                };

            else if (count > 15)
                ratios = new() {
                    { QuestionKinds.Select, 27 }, { QuestionKinds.Choices, 23 }, { QuestionKinds.YesNo, 18 },
                    { QuestionKinds.Text, 9 }, { QuestionKinds.WordBox, 11 }, { QuestionKinds.FindError, 12 },
                    { QuestionKinds.LineLink, 4 }, { QuestionKinds.MatrixCategory, 1 }, { QuestionKinds.Flow, 1},
                    { QuestionKinds.Scrambled, 1}, {QuestionKinds.Intruder, 1 }
                };

            else
                ratios = new() {
                    { QuestionKinds.Select, 27 }, { QuestionKinds.Choices, 24 }, { QuestionKinds.YesNo, 13 },
                    { QuestionKinds.Text, 11 }, { QuestionKinds.WordBox, 13 }, { QuestionKinds.FindError, 12 },
                    { QuestionKinds.LineLink, 4 }, {QuestionKinds.MatrixCategory, 1 }, { QuestionKinds.Flow, 1},
                    { QuestionKinds.Scrambled, 1}, { QuestionKinds.Intruder, 1 }
                };

            return ratios;
        }
    }
}
