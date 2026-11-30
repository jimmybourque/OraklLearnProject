using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Reflection;
using System.Text;
using static JbtiEvolution.OraklLearn.Generator.Exams.ExamGenerator;

namespace JbtiEvolution.OraklLearn.Generator.Exams
{
    internal class ExamQuestionGenerator(ITracable tracer,
        SystemSettings systemSettings, ExamSettings examSettings,
        IInferenceScopes inference, CancellationToken cancellationToken)
    {
        private readonly ITracable _tracer = tracer;
        private readonly SystemSettings _systemSettings = systemSettings;
        private readonly ExamSettings _examSettings = examSettings;
        private readonly IInferenceScopes _inference = inference;
        private readonly CancellationToken _cancellationToken = cancellationToken;

        /// <summary>
        /// Question: a statement asserts something that contains an error.
        /// The user is challenged to identify what is incorrect.
        /// </summary>
        internal bool CanCreateFindError(QuestionKindDistribution distribution, Chapter chapter, out Exam exam)
        {
            exam = new Exam();
            int findError = distribution.GetWorkingKind(QuestionKinds.FindError);

            List<RequestRoleContent> prompts = PromptBuilder.ExamFindError(
                chapter.Content!, findError, _examSettings.Language);

            if (!RequestAIJson(prompts, chapter.TaskId, out Exam? outExam))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.FindErrorBoxDeserializeJsonFailed,
                    SystemCodesMessages.ExamDeserializeJsonFailed, chapter.TaskId);
                return false;
            }

            exam = outExam!;

            if (exam.Questions.Count == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamFindErrorNoQuestionAIReturned,
                    SystemCodesMessages.ExamNoQuestionAIReturned, chapter.TaskId);
                return false;
            }

            exam.Questions.ToList().ForEach(q =>
            {
                q.Kind = QuestionKinds.FindError;
                q.QuestionText = SystemCodesMessages.ExamFindErrorQuestionText;
                q.Explanation = q.Answers.Where(e => e.IsValid).FirstOrDefault()?.Phrase;
            });

            exam.Questions.ForEach(question => FormaAnswerIndexing(question));

            return true;
        }

        /// <summary>
        /// Question: words on the left and words on the right need to be matched.
        /// The user is challenged to connect the words that are related.
        /// </summary>
        internal bool CanCreateLineLink(QuestionKindDistribution distribution, Chapter chapter, out Exam exam)
        {
            exam = new Exam();

            List<RequestRoleContent> prompts = PromptBuilder.ExamLineLink(chapter.Content!,
                _systemSettings.Exam.LineLinkCount, _examSettings.Language);

            if (!RequestAIJson(prompts, chapter.TaskId, out ExamLineLinkQuestions? objData))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamLineLinkDeserializeJsonFailed,
                    SystemCodesMessages.ExamDeserializeJsonFailed, chapter.TaskId);
                return false;
            }

            ExamLineLinkQuestions lineLinks = objData!;

            if (lineLinks.Items.Length == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamLineLinkNoQuestionAIReturned,
                    SystemCodesMessages.ExamNoQuestionAIReturned, chapter.TaskId);
                return false;
            }

            exam.Questions.Add(new ExamQuestion()
            {
                Kind = QuestionKinds.LineLink,
                QuestionText = SystemCodesMessages.ExamLineLinkQuestionText,
                Answers = lineLinks.Items.ToList().Select(l => new ExamQuestionAnswer()
                {
                    Phrase = l.Affirmation!.EndsWith(".") ? l.Affirmation.Trim() : l.Affirmation.Trim() + ".",
                    Text = l.Cause,
                    Reference = l.Effect
                }).ToList()
            });

            exam.Questions.ForEach(question => FormaAnswerIndexing(question));

            return true;
        }

        /// <summary>
        /// Question: category matrix. Words are included in matrices.
        /// The user must select which word(s) is/are included in which category/categories.
        /// </summary>
        internal bool CanCreateMatrixCategories(QuestionKindDistribution distribution, Chapter chapter, out Exam exam)
        {
            exam = new Exam();

            List<RequestRoleContent> prompts = PromptBuilder.ExamMatrixCategories(chapter.Content!,
                _systemSettings.Exam.MatrixCategoriesXCount,
                _systemSettings.Exam.MatrixCategoriesYCount,
                _examSettings.Language);

            if (!RequestAIJson(prompts, chapter.TaskId, out ExamMatrixCategoriesQuestions? objData))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamMatrixCategoriesDeserializeJsonFailed,
                    SystemCodesMessages.ExamDeserializeJsonFailed, chapter.TaskId);
                return false;
            }

            ExamMatrixCategoriesQuestions data = objData!;

            if (!(data.RootCategories?.Length > 0 && data.Vectors?.Length > 0))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamMatrixCategoriesNoQuestionAIReturned,
                    SystemCodesMessages.ExamNoQuestionAIReturned, chapter.TaskId);
                return false;
            }

            // Validate that categories and vectors are all used.
            // > Categories must be referenced by at least one vector.
            bool fromCategories = data.RootCategories
                .Any(rcat => data.Vectors?
                    .Any(vec => vec.Categories?
                        .Any(catInner => catInner.Equals(rcat)) == true) == true);

            // > Vectors must refer to an existing category.
            bool fromVector = data.Vectors?
                .Any(vec => vec.Categories?
                    .Any(vcat => data.RootCategories?
                        .Any(rcat => rcat.Equals(vcat)) == true) == true) == true;

            bool haveExplanation = data.Vectors?.All(v => !string.IsNullOrWhiteSpace(v.Explanation)) == true;

            if (!fromCategories || !fromVector || !haveExplanation)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamMatrixCategoriesAIReturned,
                   SystemCodesMessages.ExamIntegrityAIReturned, chapter.TaskId);
                return false;
            }

            exam.Questions.Add(new ExamQuestion()
            {
                Kind = QuestionKinds.MatrixCategory,
                QuestionText = SystemCodesMessages.ExamMatrixCategoriesQuestionText,
                Answers = data.Vectors!.ToList().Select(l => new ExamQuestionAnswer()
                {
                    Text = l.Name,
                    References = l.Categories?.ToList()
                }).ToList(),
                References = data.RootCategories?.ToList(),
                Explanation = string.Join(" ", data.Vectors!.Select(v => v.Explanation))
            });

            exam.Questions.ForEach(question => FormaAnswerIndexing(question));

            return true;
        }

        /// <summary>
        /// Question: the user must define the sequence of the process steps.
        /// </summary>
        internal bool CanCreateFlow(QuestionKindDistribution distribution, Chapter chapter, out Exam exam)
        {
            exam = new Exam();

            List<RequestRoleContent> prompts = PromptBuilder.ExamFlow(chapter.Content!,
                _systemSettings.Exam.FlowMinStages,
                _systemSettings.Exam.FlowMaxStages,
                _examSettings.Language);

            if (!RequestAIJson(prompts, chapter.TaskId, out ExamFlowQuestions? objData))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamFlowDeserializeJsonFailed,
                    SystemCodesMessages.ExamFlowDeserializeJsonFailed, chapter.TaskId);
                return false;
            }

            ExamFlowQuestions data = objData!;

            if (data.Status != "none" && (data.Steps == null || data.Steps.Length == 0))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamNoStepAIReturned,
                    SystemCodesMessages.ExamMissingDataAIReturned, chapter.TaskId);
                return false;
            }

            if (data.Status == "present")
            {
                exam.Questions.Add(new ExamQuestion()
                {
                    Kind = QuestionKinds.Flow,
                    QuestionText = SystemCodesMessages.ExamFlowQuestion,
                    Answers = data.Steps!.ToList().Select(s => new ExamQuestionAnswer() { Text = s.Text }).ToList(),
                    Explanation = MergeExplanations(data)
                });
                exam.Questions.ForEach(question => FormaAnswerIndexing(question));
            }

            return true;
        }

        /// <summary>
        /// Question: the user must construct a word from scrambled letters.
        /// </summary>
        internal bool CanCreateScrambled(QuestionKindDistribution distribution, Chapter chapter, out Exam exam)
        {
            exam = new Exam();

            List<RequestRoleContent> prompts = PromptBuilder.ExamScrambled(chapter.Content!, _examSettings.Language);

            if (!RequestAIJson(prompts, chapter.TaskId, out ExamQuestion? objData))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamScrambledDeserializeJsonFailed,
                    SystemCodesMessages.ExamScrambledDeserializeJsonFailed, chapter.TaskId);
                return false;
            }

            ExamQuestion question = objData!;

            question.Kind = QuestionKinds.Scrambled;
            exam.Questions.Add(question);
            exam.Questions.ForEach(question => FormaAnswerIndexing(question));

            return true;
        }


        /// <summary>
        /// Question: the user must find the odd word out among several others that share a common link.
        /// </summary>
        internal bool CanCreateIntruder(QuestionKindDistribution distribution, Chapter chapter, out Exam exam)
        {
            exam = new Exam();

            List<RequestRoleContent> prompts = PromptBuilder.ExamIntruder(chapter.Content!, _examSettings.Language);

            if (!RequestAIJson(prompts, chapter.TaskId, out ExamQuestion? objData))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamIntruderDeserializeJsonFailed,
                    SystemCodesMessages.ExamIntruderDeserializeJsonFailed, chapter.TaskId);
                return false;
            }

            ExamQuestion question = objData!;

            question.Kind = QuestionKinds.Intruder;
            exam.Questions.Add(question);
            exam.Questions.ForEach(question => FormaAnswerIndexing(question));

            return true;
        }

        /// <summary>
        /// Generate sentences with missing words. The sentences are of type "WordBox".
        /// </summary>
        internal bool CanCreateWordBox(QuestionKindDistribution distribution, Chapter chapter, out Exam exam)
        {
            exam = new Exam();

            int wordbox = distribution.GetWorkingKind(QuestionKinds.WordBox);

            List<RequestRoleContent> prompts = PromptBuilder.ExamWordBox(
                chapter.Content!, wordbox, _examSettings.Language);

            if (!RequestAIJson(prompts, chapter.TaskId, out ExamWordBoxQuestions? objData))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamWordBoxDeserializeJsonFailed,
                    SystemCodesMessages.ExamDeserializeJsonFailed, chapter.TaskId);
                return false;
            }

            ExamWordBoxQuestions wordExam = objData!;

            if (wordExam.Items.Count == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamWordBoxNoQuestionAIReturned,
                    SystemCodesMessages.ExamNoQuestionAIReturned, chapter.TaskId);
                return false;
            }

            // Add 1 here if < 1 question, otherwise, the requested number
            while (wordExam.Items.Count > 0)
            {
                var wordItem = wordExam.Items.First();

                // Construct the sentence with the missing words
                string wordAnswer = wordItem.Content;
                foreach (string word in wordItem.Words)
                    wordAnswer = ReplaceFirstOccurrence(wordAnswer, "[%]", word);

                ExamQuestion wordQuestion = new()
                {
                    Kind = QuestionKinds.WordBox,
                    QuestionText = SystemCodesMessages.ExamWordBoxQuestionTitle,
                    Phrase = wordItem.Content,
                    Explanation = string.Format(SystemCodesMessages.ExamCorrectSentence, wordAnswer)
                };

                // Define the order of the correct words in the sentence. This way, the exam generator
                // will know which word goes in which blank of the sentence.
                foreach (var word in wordItem.Words)
                {
                    wordQuestion.Answers.Add(new ExamQuestionAnswer()
                    {
                        Text = word,
                        IsValid = true,
                    });
                }

                var badWords = wordItem.Badwords.Select(wordItem => new ExamQuestionAnswer() { Text = wordItem }).ToList();

                if (badWords.Count > 0)
                    wordQuestion.Answers.AddRange(badWords);

                exam.Questions.Add(wordQuestion);
                wordExam.Items.Remove(wordItem);
            }

            exam.Questions.ForEach(question => FormaAnswerIndexing(question));
            return true;
        }

        /// <summary>
        /// Question: the user is challenged to identify the following:
        /// - the choice that answers the question
        /// - the choices that answer the question
        /// - the text that answers the question
        /// </summary>
        internal bool CanCreateMixedQuestions(QuestionKindDistribution distribution, Chapter chapter, out Exam? exam)
        {
            List<RequestRoleContent> prompts = PromptBuilder.ExamEasyQuestions(_examSettings, chapter,
                distribution.GetWorkingKind(QuestionKinds.Choices),
                distribution.GetWorkingKind(QuestionKinds.YesNo),
                distribution.GetWorkingKind(QuestionKinds.Text),
                distribution.GetWorkingKind(QuestionKinds.Select));

            if (!RequestAIJson<Exam>(prompts, chapter.TaskId, out Exam? objData))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamDeserializeJsonFailed,
                    SystemCodesMessages.ExamDeserializeJsonFailed, chapter.TaskId);
                exam = null;
                return false;
            }

            exam = objData!;

            if (exam.Questions.Count == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ExamNoQuestionAIReturned,
                    SystemCodesMessages.ExamNoQuestionAIReturned, chapter.TaskId);
                exam = null;
                return false;
            }

            exam.Questions.ForEach(question => FormaAnswerIndexing(question));
            return true;
        }

        /// <summary>
        /// Calls the OpenAI API with resilience against bad data generation and network 
        /// communication failures.
        /// </summary>
        private bool RequestAIJson<T>(List<RequestRoleContent> prompts, string taskId, out T? obj)
        {
            var request = new RequestChat(_inference.LongContentChat.Model, prompts)
            {
                Count = 1,
                MaxTokens = _systemSettings.DefaultMaxTokens,
                Temperature = 0.8F,
                TopP = 1,
                FrequencyPenalty = 0,
                PresencePenalty = 0,
                OutputFormat = LlmOutputFormat.Json
            };

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "CantDefineMethodName";

            int retry = 0;
            int retryMax = 3;

            bool CanRetry(int code, string message)
            {
                if (retry < retryMax)
                {
                    _tracer.TraceEvent(Severity.Information, code, message, taskId);

                    _tracer.TraceEvent(Severity.Information, SystemCodes.ExamNoResponseAIRetry,
                        string.Format(SystemCodesMessages.ExamNoResponseAIRetry, retry, retryMax), taskId);

                    retry++;
                    return true;
                }

                return false;
            }

            do
            {
                (string? contentOut, IncomeUsage? _) = _inference.LongContentChat
                    .CompleteChat(request, methodName, _cancellationToken).GetAwaiter().GetResult();

                if (contentOut == null)
                {
                    if (CanRetry(SystemCodes.ExamNoResponseAI, SystemCodesMessages.ExamNoResponseAI))
                        continue;

                    _tracer.TraceEvent(Severity.Error, SystemCodes.ExamNoResponseAI,
                        SystemCodesMessages.ExamNoResponseAI, taskId);

                    obj = default;
                    return false;
                }

                // Accept only a complete JSON document (optionally wrapped in a complete ```json fence).
                // Do not extract a valid-looking fragment from prose or injected instructions surrounding it.
                if (!LlmOutputGuard.TryParseStrictJson<T>(contentOut, out obj))
                {
                    obj = default;

                    if (CanRetry(SystemCodes.ExamDeserializeException,
                        SystemCodesMessages.ExamDeserializeException))
                        continue;

                    _tracer.TraceEvent(Severity.Error, SystemCodes.ExamDeserializeException,
                        SystemCodesMessages.ExamDeserializeException, taskId);

                    return false;
                }

                return true;
            }
            while (retry < retryMax);


            // Should never occur!
            _tracer.TraceEvent(Severity.Error, SystemCodes.ExamNoResponseAIInternalError,
                SystemCodesMessages.ExamNoResponseAIInternalError, taskId);

            obj = default;
            return false;
        }

        private static string MergeExplanations(ExamFlowQuestions data)
        {
            StringBuilder explanations = new();

            for (int i = 0; i < data.Steps!.Length; i++)
                explanations.AppendLine($"[{i + 1}] {data.Steps[i].Explanation}");

            return explanations.ToString();
        }

        private static void FormaAnswerIndexing(ExamQuestion question)
        {
            if (question.Answers == null)
                return;

            for (int i = 0; i < question.Answers.Count; i++)
                question.Answers[i].Index = i + 1;
        }
    }
}
