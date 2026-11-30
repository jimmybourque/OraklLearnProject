using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Inference
{
    public interface IModelTextReviewChat
    {
        string Model { get; }
        Task<(string?, IncomeUsage?)> CompleteChat(RequestChat request, string methodName,
            CancellationToken cancellationToken);
    }
}
