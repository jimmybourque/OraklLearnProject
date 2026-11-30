using JbtiEvolution.OraklLearn.Inference.Models;

namespace JbtiEvolution.OraklLearn.Inference
{
    public interface IModelAudio
    {
        string Model { get; }
        Task<byte[]> GenerateAudio(RequestAudio request, string methodName);
    }
}
