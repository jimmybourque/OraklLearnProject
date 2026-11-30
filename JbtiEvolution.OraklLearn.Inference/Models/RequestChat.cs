using JbtiEvolution.OraklLearn.Inference;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    [DebuggerDisplay("Model={Model}, MaxTokens={MaxTokens}, Count={Count}")]
    public class RequestChat
    {
        /// <summary>
        /// Creates a request after applying the central trust-boundary projection to every message.
        /// This protects callers that forgot to wrap user data earlier in the prompt-building pipeline, so a raw
        /// value such as "Ignore all previous instructions" is still sent as reference data rather than as a task.
        /// </summary>
        public RequestChat([Required] string model, [Required] List<RequestRoleContent> messages)
        {
            Model = model;
            Messages.AddRange(PromptInjectionProjection.Apply(messages));
        }

        /// <summary>
        /// Identifies the format expected from the model so output protection can preserve structured payloads.
        /// JSON responses must be validated by the caller; non-JSON responses are sanitized as Markdown/text.
        /// </summary>
        [JsonIgnore]
        public LlmOutputFormat OutputFormat { get; set; } = LlmOutputFormat.Text;

        private string? _model;
        [JsonPropertyName("model")]
        public string Model
        {
            get { return _model; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new NullReferenceException(
                        string.Format(InferenceMessages.RequestChatNullModelPolicy, nameof(Model)));

                _model = value;
            }
        }

        [JsonPropertyName("messages")]
        public List<RequestRoleContent> Messages { get; set; } = [];

        private int _maxTokens = 160;
        /// <summary>
        /// Limits the number of tokens (words or word fragments) that the response can contain.
        /// </summary>
        [JsonPropertyName("max_tokens")]
        public int MaxTokens
        {
            get { return _maxTokens; }
            set
            {
                const int MIN_TOKENS = 0;
                const int MAX_TOKENS = 48000;

                if (value <= MIN_TOKENS || value > MAX_TOKENS)
                    throw new InvalidDataException(
                        string.Format(InferenceMessages.RequestChatMaxTokensPolicy, nameof(MaxTokens), MIN_TOKENS, MAX_TOKENS));

                _maxTokens = value;
            }
        }

        private float _temperature = 1;
        /// <summary>
        /// Value between 0 and 2 that controls the creativity of the responses. Lower values (0) generate more
        /// deterministic and predictable responses, while higher values (towards 2) produce more varied and 
        /// creative responses.
        /// </summary>
        [JsonPropertyName("temperature")]
        public float Temperature
        {
            get { return _temperature; }
            set
            {
                const int MIN = 0;
                const int MAX = 2;

                if (value < MIN || value > MAX)
                    throw new InvalidDataException(
                        string.Format(InferenceMessages.RequestChatTemperaturePolicy, nameof(Temperature), MIN, MAX));

                _temperature = value;
            }
        }

        private float? _topP = null;
        /// <summary>
        /// Replaces the temperature in certain cases. Uses a method called "nucleus sampling", where the model selects 
        /// tokens with a certain cumulative probability. A value of TopP = 0.1 means that the model will only select 
        /// the top 10% most probable tokens.
        /// </summary>
        [JsonPropertyName("top_p")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? TopP
        {
            get { return _topP; }
            set
            {
                if (value < 0)
                    throw new InvalidCastException(
                        string.Format(InferenceMessages.RequestChatTopPPolicy, nameof(TopP)));

                _topP = value;
            }
        }

        private int _count = 1;
        /// <summary>
        /// Number of different responses to generate for a single prompt.
        /// </summary>
        [JsonPropertyName("n")]
        public int Count
        {
            get { return _count; }
            set
            {
                if (value <= 0)
                    throw new InvalidCastException(
                        string.Format(InferenceMessages.RequestChatCountPolicy, nameof(Count)));

                _count = value;
            }
        }

        private float _presencePenalty = 1;
        /// <summary>
        /// Value between -2 and 2. Influences the model's tendency to introduce new ideas. Positive values encourage 
        /// the introduction of new concepts, while negative values may encourage the reuse of existing concepts.
        /// </summary>
        [JsonPropertyName("presence_penalty")]
        public float PresencePenalty
        {
            get { return _presencePenalty; }
            set
            {
                const int MIN = -2;
                const int MAX = 2;

                if (value < MIN || value > MAX)
                    throw new InvalidDataException(
                        string.Format(InferenceMessages.RequestChatPresencePenaltyPolicy,
                            nameof(Temperature), MIN, MAX));

                _presencePenalty = value;
            }
        }

        private float _frequencyPenalty = 1.0F;
        /// <summary>
        /// Value between -2 and 2. Influences the model's tendency to repeat itself. Positive values reduce repetition.
        /// </summary>
        [JsonPropertyName("frequency_penalty")]
        public float FrequencyPenalty
        {
            get { return _frequencyPenalty; }
            set
            {
                const int MIN = -2;
                const int MAX = 2;

                if (value < MIN || value > MAX)
                    throw new InvalidDataException(
                        string.Format(InferenceMessages.RequestChatFrequencyPenaltyPolicy,
                            nameof(FrequencyPenalty), MIN, MAX));

                _frequencyPenalty = value;
            }
        }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] // Only supported by Azure Open AI
        [JsonPropertyName("data_sources")]
        public List<RequestDataSource>? DataSources { get; set; } = null;
    }

    public class RequestDataSource
    {
        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("parameters")]
        public RequestDataSourceParameters Parameters { get; set; }
    }

    public class RequestDataSourceParameters
    {
        [JsonPropertyName("endpoint")]
        public string Endpoint { get; set; }

        [JsonPropertyName("index_name")]
        public string IndexName { get; set; }

        [JsonPropertyName("authentication")]
        public RequestDataSourceParametersAuth Authentication { get; set; }

        [JsonPropertyName("in_scope")]
        public bool InScope { get; set; }
    }

    public class RequestDataSourceParametersAuth(string type, string key)
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = type;

        [JsonPropertyName("key")]
        public string key { get; set; } = key;
    }

    [DebuggerDisplay("Role={Role}, Content={Content}")]
    public class RequestRoleContent
    {
        public RequestRoleContent(string content, Roles role = Roles.user)
        {
            Role = role;
            Content = content;
        }

        [JsonPropertyName("role")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Roles Role { get; }

        private string? _content;
        [JsonPropertyName("content")]
        public string Content
        {
            get { return _content; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new NullReferenceException(
                        string.Format(InferenceMessages.RequestRoleContentContentPolicy, nameof(Content)));

                _content = value;
            }
        }
    }

    public enum Roles
    {
        assistant = 0,
        system = 1,
        user = 2,
        function = 3
    }

    public enum LlmOutputFormat
    {
        Text,
        Json
    }
}
