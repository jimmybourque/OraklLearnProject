using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(ExamReviewTransaction))]
    [ProcessingMessage(typeof(ExamReviewMessageV1))]
    public class ExamReviewProcessor(ExamReviewTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<ExamReviewTransaction>(transaction, schema, cancellationToken)
    {
        delegate void SetValueDelegate(string value);

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                Parallel.For(0, Transaction.Questions.Count,
                    new() { MaxDegreeOfParallelism = 100, CancellationToken = cancellationToken },
                    i => CorrectQuestion(Transaction.Questions[i]));

                return true; // If no mistake found, return success

            }, cancellationToken);
        }

        protected override void UpdateTransaction(ExamReviewTransaction transaction)
        {
            transaction.Questions = Transaction.Questions;
            transaction.Language = Transaction.Language;
        }

        private void CorrectQuestion(ExamQuestion question)
        {
            List<Task> list = [];

            list.Add(CorrectText(question.QuestionText, (value) => question.QuestionText = value));
            list.Add(CorrectText(question.Phrase, (value) => question.Phrase = value, kind: question.Kind));
            list.Add(CorrectText(question.Affirmation, (value) => question.Affirmation = value));
            list.Add(CorrectText(question.Correction, (value) => question.Correction = value));
            list.Add(CorrectText(question.Explanation, (value) => question.Explanation = value));

            if (question.References?.Count > 0)
                for (int r = 0; r < question.References!.Count; r++)
                {
                    int index = r;
                    list.Add(CorrectText(question.References[index], (value) => question.References[index] = value));
                }

            if (question.Answers != null)
                foreach (var answer in question.Answers)
                {
                    list.Add(CorrectText(answer.Text, (value) => answer.Text = value));
                    list.Add(CorrectText(answer.Reference, (value) => answer.Reference = value));
                    list.Add(CorrectText(answer.Phrase, (value) => answer.Phrase = value));

                    if (answer.References?.Count > 0)
                        for (int r = 0; r < answer.References!.Count; r++)
                        {
                            int index = r;
                            list.Add(CorrectText(answer.References[index], (value) => answer.References[index] = value));
                        }
                }

            Task.WaitAll([.. list]);
        }

        private async Task CorrectText(string? text, SetValueDelegate run, string? kind = null)
        {
            async Task _CorrectText()
            {
                // Avoid analyzing text that is missing or contains fewer than [n] characters.
                if (text == null || text.Length <= 4)
                    return;

                var inference = new InferenceScopes(Tracer);
                inference.TraceModels();


                var prompts = PromptBuilder.ReviewText(text, Transaction.Language, kind);
                RequestChat request = new(inference.TextReviewChat.Model, prompts)
                {
                    MaxTokens = Math.Min(4096, (int)(text.Length * 2.4)),
                    Temperature = 0.1F
                };


                (string? response, IncomeUsage? _) = await inference.TextReviewChat
                    .CompleteChat(request, "Process", CancellationToken);

                // If an error has occured, returns the original text
                if (response == null)
                    run(text);

                // Returning '--' indicates that it is not a valid word or a correctable text.
                else if (response!.StartsWith("--"))
                    run(text);

                else
                    run(response);
            }

            await _CorrectText();
        }
    }
}


