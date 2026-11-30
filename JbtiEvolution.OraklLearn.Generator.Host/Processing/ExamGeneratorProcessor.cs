using JbtiEvolution.OraklLearn.Generator.Exams;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
    [ProcessingTransaction(typeof(ExamGenerationTransaction))]
    [ProcessingMessage(typeof(ExamGeneratorMessageV1))]
    public class ExamGeneratorProcessor(ExamGenerationTransaction transaction, string schema, CancellationToken cancellationToken)
        : MessageProcessorBase<ExamGenerationTransaction>(transaction, schema, cancellationToken)
    {
        private ExamGenerator? _process;

        protected override Task<bool> RunAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                IInferenceScopes inference = new InferenceScopes(Tracer);

                _process = new(Transaction.Settings!, Settings.System, inference, Tracer, CatalogStorage,
                    ProfileStorage, Transaction.UserId, cancellationToken);
                _process.Process(Transaction.Id);

                return _process.State == States.Completed;

            }, cancellationToken);
        }

        protected override void UpdateTransaction(ExamGenerationTransaction transaction)
        {
            transaction.Settings = Transaction.Settings;

            // The generator can fail during construction, before _process is assigned.
            // Preserve the error snapshot without masking the original exception.
            if (_process is null)
                return;

            transaction.Exam = _process.Exam;
            transaction.BookTitle = _process.BookTitle;
        }
    }
}


