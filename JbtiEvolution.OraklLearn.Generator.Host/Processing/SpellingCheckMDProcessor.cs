using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(SpellingCheckMdTransaction))]
    [ProcessingMessage(typeof(SpellingCheckMDMessageV1))]
    public class SpellingCheckMDProcessor(SpellingCheckMdTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<SpellingCheckMdTransaction>(transaction, schema, cancellationToken)
    {
        private SpellingCheckMdItem[]? _spellingItems;

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);
                TextReviewer reviewer = new(Tracer, inference, Transaction.UserId, CancellationToken);

                if (!reviewer.SpellingCheck(Transaction, out SpellingCheckMdItem[]? spellingItems))
                    return false;

                _spellingItems = spellingItems;
                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(SpellingCheckMdTransaction transaction)
        {
            transaction.Matches = _spellingItems;
            transaction.Text = Transaction.Text;
        }
    }
}


