using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    public abstract class QuestionValidatorBase(ExamQuestionTypes kind) : IQuestionValidable
    {
        public ExamQuestionSchema Schema { get; } = new()
        {
            Kind = kind.ToString().ToLower(),
            QuestionText = new()
            {
                Label = QuestionValidation.Question,
                Minimum = 15,
                MinimumWarning = 50,
                Maximum = 300,
                MaximumWarning = 200
            },
            Explanation = new()
            {
                Label = QuestionValidation.Explanation,
                Minimum = 15,
                MinimumWarning = 100,
                Maximum = 1000,
                MaximumWarning = 800
            },
            ChapterIndex = new(1, 200),
            ChapterName =new()
            {
                Label = QuestionValidation.Chapter,
                Minimum = 1,
                Maximum = 200
            },
            SectionIndex = new(1, 200),
            SectionName = new()
            {
                Label = QuestionValidation.Section,
                Minimum = 1,
                Maximum = 200
            },
        };

        public List<ValidationError> Errors { get; } = [];

        public virtual bool Validate(ExamQuestion question)
        {
            if (Schema.QuestionText != null)
                IsValidText(question, null, question.QuestionText, Schema.QuestionText);
            else if (!string.IsNullOrWhiteSpace(question.QuestionText))
                AddNotPermitted(question, nameof(Schema.QuestionText));

            if (Schema.Explanation != null)
                IsValidText(question, null, question.Explanation, Schema.Explanation);
            else if (!string.IsNullOrWhiteSpace(question.Explanation))
                AddNotPermitted(question, nameof(Schema.Explanation));

            if (Schema.Affirmation != null)
                IsValidText(question, null, question.Affirmation, Schema.Affirmation);
            else if (!string.IsNullOrWhiteSpace(question.Affirmation))
                AddNotPermitted(question, nameof(Schema.Affirmation));

            if (Schema.Correction != null)
                IsValidText(question, null, question.Correction, Schema.Correction);
            else if (!string.IsNullOrWhiteSpace(question.Correction))
                AddNotPermitted(question, nameof(Schema.Correction));

            if (Schema.References != null)
                IsValidTextList(question, null, question.References, Schema.References);
            else if (question.References?.Count > 0)
                AddNotPermitted(question, nameof(Schema.References));

            if (Schema.Phrase != null)
                IsValidText(question, null, question.Phrase, Schema.Phrase);
            else if (!string.IsNullOrWhiteSpace(question.Phrase))
                AddNotPermitted(question, nameof(Schema.Phrase));

            AreValidAnswerIndexes(question);
            AnswerTextsAreNoDuplicated(question);

            if (Schema.Answers != null)
            {
                if (Schema.Answers.Range != null)
                    IsValidRange(question, question.Answers?.Count ?? 0, Schema.Answers.Range);

                if (Schema.Answers.IsValid != null)
                    AreValidMarks(question, Schema.Answers.IsValid);

                question.Answers?.ForEach(answer =>
                {
                    if (Schema.Answers.Text != null)
                        IsValidText(question, answer, answer.Text, Schema.Answers.Text);
                    else if (!string.IsNullOrWhiteSpace(answer.Text))
                        AddNotPermitted(question, nameof(answer.Text));

                    if (Schema.Answers.Phrase != null)
                        IsValidText(question, answer, answer.Phrase, Schema.Answers.Phrase);
                    else if (!string.IsNullOrWhiteSpace(answer.Phrase))
                        AddNotPermitted(question, nameof(answer.Phrase));

                    if (Schema.Answers.Reference != null)
                        IsValidText(question, answer, answer.Reference, Schema.Answers.Reference);
                    else if (!string.IsNullOrWhiteSpace(answer.Reference))
                        AddNotPermitted(question, nameof(answer.Reference));

                    if (Schema.Answers.References != null)
                        IsValidTextList(question, answer, answer.References, Schema.Answers.References);
                    else if (answer.References?.Count > 0)
                        AddNotPermitted(question, nameof(Schema.References));
                });
            }
            else if (question.Answers?.Count > 0)
                AddNotPermitted(question, nameof(question.Answers));


            ValidateCustom(question);
            return !Errors.Any(e => e.IsFatal);
        }

        private void AddNotPermitted(ExamQuestion question, string propName)
        {
            AddFatal(question,
                string.Format(QuestionValidation.ValueNotPermittedForKind, propName, question.Kind));
        }

        protected virtual void ValidateCustom(ExamQuestion question) { }

        protected void AnswerTextsAreNoDuplicated(ExamQuestion question)
        {
            if (Schema.Answers?.Text == null || question.Answers == null)
                return;

            List<string?> texts = question.Answers.Select(ans => ans.Text).ToList();

            if (texts.GroupBy(x => x).Any(g => g.Count() > 1))
                AddFatal(question, string.Format(QuestionValidation.DuplicateValueNotPermitted, Schema.Answers.Text.Label));
        }

        protected bool AreValidAnswerIndexes(ExamQuestion question)
        {
            if (question.Answers == null)
                return true;

            for (var i = 0; i < question.Answers.Count; i++)
            {
                if (question.Answers[i].Index != i + 1)
                {
                    AddFatal(question, QuestionValidation.MissingOrInvalidAnswerIndexing);
                    return false;
                }
            }

            return true;
        }

        protected bool IsValidRange(ExamQuestion question, int count, Range policy)
        {
            if (count < policy.Minimum || count > policy.Maximum)
            {
                AddFatal(question, string.Format(QuestionValidation.InvalidRange,
                    policy.Label.ToLower(), policy.Minimum, policy.Maximum));
                return false;
            }

            return true;
        }

        protected bool IsValidTextList(ExamQuestion question,
            ExamQuestionAnswer? answer, List<string>? references, TextList policy)
        {
            int count = references?.Count ?? 0;

            if (policy.Range != null)
            {
                if (count < policy.Range.Minimum || count > policy.Range.Maximum)
                {
                    AddFatal(question, answer, string.Format(QuestionValidation.InvalidRange,
                        policy.Range.Label.ToLower(), policy.Range.Minimum, policy.Range.Maximum));
                    return false;
                }
            }

            if (policy.Text != null && count > 0)
            {
                if (references!.All(refe => refe == null ||
                     refe.Length < policy.Text.Minimum || refe.Length > policy.Text.Maximum))
                {
                    AddFatal(question, answer, string.Format(QuestionValidation.InvalidLength,
                        policy.Text.Label.ToLower(), policy.Text.Minimum, policy.Text.Maximum));
                    return false;
                }
            }

            return true;
        }

        protected static int MarkedValidCount(ExamQuestion question)
        {
            return question.Answers?.Where(a => a.IsValid).Count() ?? 0;
        }

        protected static int MarkedInvalidCount(ExamQuestion question)
        {
            return question.Answers?.Where(a => !a.IsValid).Count() ?? 0;
        }

        protected bool AreValidMarks(ExamQuestion question, MarkingValidOffset policy)
        {
            bool result = true;

            if (policy.Valid != null)
                if (MarkedValidCount(question) < policy.Valid.Minimum ||
                    MarkedValidCount(question) > policy.Valid.Maximum)
                {
                    AddFatal(question, string.Format(QuestionValidation.InvalidValidMarkRange,
                        policy.Valid.Minimum, policy.Valid.Maximum, policy.Label.ToLower()));
                    return false;
                }

            if (policy.Invalid != null)
                if (MarkedInvalidCount(question) < policy.Invalid.Minimum ||
                    MarkedInvalidCount(question) > policy.Invalid.Maximum)
                {
                    AddFatal(question, string.Format(QuestionValidation.InvalidInvalidMarkRange,
                        policy.Invalid.Minimum, policy.Invalid.Maximum, policy.Label.ToLower()));
                    return false;
                }

            return result;
        }

        protected bool IsValidText(ExamQuestion question, ExamQuestionAnswer? answer, string? value, TextLength policy)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                AddFatal(question, answer, string.Format(QuestionValidation.InvalidTextMissingValue, policy.Label.ToLower()));
                return false;
            }

            if (value.Length < policy.Minimum)
            {
                AddFatal(question, answer,
                    string.Format(QuestionValidation.TextLengthTooShort, policy.Label.ToLower()));
                return false;
            }

            if (value.Length > policy.Maximum)
            {
                AddFatal(question, answer,
                    string.Format(QuestionValidation.TextLengthTooLong, policy.Label.ToLower()));
                return false;
            }

            if (policy.MinimumWarning.HasValue && value.Length > policy.MinimumWarning)
                AddWarning(question, answer,
                    string.Format(QuestionValidation.ShouldLengthenText, policy.Label.ToLower()));


            if (policy.MaximumWarning.HasValue && value.Length > policy.MaximumWarning)
                AddWarning(question, answer,
                    string.Format(QuestionValidation.ShouldShortenText, policy.Label.ToLower()));

            return true;
        }

        protected void AddWarning(ExamQuestion question, string message)
        {
            Errors.Add(new ValidationError()
            {
                QuestionIndex = question.Index,
                IsFatal = false,
                Message = message
            });
        }

        protected void AddFatal(ExamQuestion question, string message)
        {
            Errors.Add(new ValidationError()
            {
                QuestionIndex = question.Index,
                IsFatal = true,
                Message = message
            });
        }

        protected void AddWarning(ExamQuestion question, ExamQuestionAnswer? answer, string message)
        {
            Errors.Add(new ValidationError()
            {
                QuestionIndex = question.Index,
                AnswerIndex = answer?.Index,
                IsFatal = false,
                Message = message
            });
        }

        protected void AddFatal(ExamQuestion question, ExamQuestionAnswer? answer, string message)
        {
            Errors.Add(new ValidationError()
            {
                QuestionIndex = question.Index,
                AnswerIndex = answer?.Index,
                IsFatal = true,
                Message = message
            });
        }
    }
}
