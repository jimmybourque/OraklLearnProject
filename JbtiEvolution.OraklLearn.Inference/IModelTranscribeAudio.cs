using JbtiEvolution.OraklLearn.Inference.Models;

namespace JbtiEvolution.OraklLearn.Inference
{
    public interface IModelTranscribeAudio
    {
        string Model { get; }
        Task<AudioSynchronization> TranscribeAudio(Stream audio, string fileName, string methodName);
    }
}
