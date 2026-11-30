using JbtiEvolution.OraklLearn.OpenAI.Models;

namespace JbtiEvolution.OraklLearn.Inference
{
    public interface IModelImage
    {
        string Model { get; }
        Task<ResponseImage> GenerateImage(RequestImage request, CancellationToken cancellationToken);
    }
}