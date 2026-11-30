using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Inference
{
    public interface IInferenceScopes
    {
        IModelAudio Audio { get; }
        IModelDefaultChat DefaultChat { get; }
        IModelFinetune Finetune { get; }
        IModelImage Image { get; }
        IModelLongContentChat LongContentChat { get; }
        IModelModeration Moderation { get; }
        IModelTextReviewChat TextReviewChat { get; }
        IModelTranscribeAudio TranscribeAudio { get; }
        IModelSpellingCheck SpellingCheck { get; }
        void TraceModels();
    }
}
