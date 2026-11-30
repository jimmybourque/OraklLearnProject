using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(FinetunePromptTransaction))]
    [ProcessingMessage(typeof(FinetunePromptMessageV1))]
    public class FinetunePromptProcessor(FinetunePromptTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<FinetunePromptTransaction>(transaction, schema, cancellationToken)
    {
        private string[] _prompts = [];

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);
                TopicFinetuner tuner = new(Tracer, ProfileStorage, inference, Transaction.UserId, CancellationToken);

                if (!tuner.FinetunePrompt(Transaction, out string[] prompts))
                    return false;

                _prompts = prompts;
                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(FinetunePromptTransaction transaction)
        {
            transaction.Settings = Transaction.Settings;
            transaction.Prompts = _prompts;
        }
    }
}


