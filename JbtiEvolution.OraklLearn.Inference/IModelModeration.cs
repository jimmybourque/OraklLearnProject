using JbtiEvolution.OraklLearn.OpenAI.Models;

namespace JbtiEvolution.OraklLearn.Inference
{
    public interface IModelModeration
    {
        string Model { get; }
        Task<ResponseModeration> ModerateContent(RequestModeration request, string methodName, CancellationToken cancellationToken);
    }
}