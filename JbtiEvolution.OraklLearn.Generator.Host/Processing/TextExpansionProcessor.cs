using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [ProcessingTransaction(typeof(TextExpansionTransaction))]
    [ProcessingMessage(typeof(TextExpansionMessageV1))]
    public class TextExpansionProcessor(TextExpansionTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<TextExpansionTransaction>(transaction, schema, cancellationToken)
    {
        private string? _expandedContent = null;

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                TextExpander expander = new(Settings.System, Tracer, inference, Transaction.Language!,
                    cancellationToken)
                {
                    BookTitle = Transaction.BookTitle,
                    SectionTitle = Transaction.SectionTitle,
                    ChapterTitle = Transaction.ChapterTitle
                };

                if (!expander.Expand(Transaction.Content, Transaction.Level, Transaction.Layout))
                    return false;

                _expandedContent = expander.ExpandedText;
                return true;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(TextExpansionTransaction transaction)
        {
            transaction.Content = Transaction.Content;
            transaction.ExpandedContent = _expandedContent;
            transaction.Level = Transaction.Level;
            transaction.Layout = transaction.Layout;
            transaction.BookTitle = Transaction.BookTitle;
            transaction.SectionTitle = Transaction.SectionTitle;
            transaction.ChapterTitle = Transaction.ChapterTitle;
        }
    }
}


