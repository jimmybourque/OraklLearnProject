using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class InferenceSettings
    {
        public InferenceApiSettings[] Apis { get; set; }

        public InferenceScopesSettings Scopes { get; set; }
    }

    [DebuggerDisplay("Id={Id}, Class={Class}, Url={Url}")]
    public class InferenceApiSettings
    {
        [Required]
        public string Id { get; set; }

        [Required]
        public string Class { get; set; }

        [Required]
        public string Url { get; set; }

        [Required]
        public int HttpTimeoutSeconds { get; set; }

        [Required]
        public string Secret { get; set; }
    }

    public class InferenceScopesSettings
    {
        [DebuggerDisplay("Model={DefaultChat.Model}, Api={DefaultChat.Api}")]
        [Required]
        public InferenceScopeSettings DefaultChat { get; set; }

        [DebuggerDisplay("Model={FinetuneChat.Model}, Api={FinetuneChat.Api}")]
        [Required]
        public InferenceScopeSettings FinetuneChat { get; set; }

        [DebuggerDisplay("Model={LongContentChat.Model}, Api={LongContentChat.Api}")]
        [Required]
        public InferenceScopeSettings LongContentChat { get; set; }

        [DebuggerDisplay("Model={TextReviewChat.Model}, Api={TextReviewChat.Api}")]
        [Required]
        public InferenceScopeSettings TextReviewChat { get; set; }

        [DebuggerDisplay("Model={Moderation.Model}, Api={Moderation.Api}")]
        [Required]
        public InferenceScopeSettings Moderation { get; set; }

        [DebuggerDisplay("Model={Image.Model}, Api={Image.Api}")]
        [Required]
        public InferenceScopeSettings Image { get; set; }

        [DebuggerDisplay("Model={Audio.Model}, Api={Audio.Api}")]
        [Required]
        public InferenceScopeSettings Audio { get; set; }

        [DebuggerDisplay("Model={TranscribeAudio.Model}, Api={TranscribeAudio.Api}")]
        [Required]
        public InferenceScopeSettings TranscribeAudio { get; set; }

        [DebuggerDisplay("Model={SpellingCheck.Model}, Api={SpellingCheck.Api}")]
        [Required]
        public InferenceScopeSettings SpellingCheck { get; set; }
    }

    [DebuggerDisplay("Model={Model}, Api={Api}")]
    public class InferenceScopeSettings
    {
        [Required]
        public string Model { get; set; }

        [Required]
        public string Api { get; set; }

        public string? DataSource { get; set; }

        /// <summary>
        /// Maximum duration, in seconds, allowed for an inference operation in this scope before
        /// it is cancelled. Keeping this setting on the scope allows models sharing the same API
        /// endpoint to use different execution limits.
        /// </summary>
        [Range(10, 500)]
        public int TimeoutSeconds { get; set; } = 60;
    }
}
