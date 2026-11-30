using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Tracing;
using NAudio.Wave;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    public class InferenceScopes : IInferenceScopes
    {
        private readonly ITracable _tracer;

        public IModelDefaultChat DefaultChat { get; private set; }
        public IModelFinetune Finetune { get; private set; }
        public IModelLongContentChat LongContentChat { get; private set; }
        public IModelTextReviewChat TextReviewChat { get; private set; }
        public IModelModeration Moderation { get; private set; }
        public IModelAudio Audio { get; private set; }
        public IModelTranscribeAudio TranscribeAudio { get; private set; }
        public IModelImage Image { get; private set; }
        public IModelSpellingCheck SpellingCheck { get; private set; }

        public InferenceScopes(ITracable tracer)
        {
            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));

            InitModels();
        }

        private void InitModels()
        {
            var api = GetApiSettings(Settings.Inference.Scopes.DefaultChat.Api);
            var model = Settings.Inference.Scopes.DefaultChat.Model;
            var timeout = Settings.Inference.Scopes.DefaultChat.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                DefaultChat = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");


            api = GetApiSettings(Settings.Inference.Scopes.FinetuneChat.Api);
            model = Settings.Inference.Scopes.FinetuneChat.Model;
            timeout = Settings.Inference.Scopes.FinetuneChat.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                Finetune = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");


            api = GetApiSettings(Settings.Inference.Scopes.LongContentChat.Api);
            model = Settings.Inference.Scopes.LongContentChat.Model;
            timeout = Settings.Inference.Scopes.LongContentChat.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                LongContentChat = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");


            api = GetApiSettings(Settings.Inference.Scopes.TextReviewChat.Api);
            model = Settings.Inference.Scopes.TextReviewChat.Model;
            timeout = Settings.Inference.Scopes.TextReviewChat.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                TextReviewChat = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");


            api = GetApiSettings(Settings.Inference.Scopes.Moderation.Api);
            model = Settings.Inference.Scopes.Moderation.Model;
            timeout = Settings.Inference.Scopes.Moderation.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                Moderation = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");


            api = GetApiSettings(Settings.Inference.Scopes.Audio.Api);
            model = Settings.Inference.Scopes.Audio.Model;
            timeout = Settings.Inference.Scopes.Audio.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                Audio = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");


            api = GetApiSettings(Settings.Inference.Scopes.TranscribeAudio.Api);
            model = Settings.Inference.Scopes.TranscribeAudio.Model;
            timeout = Settings.Inference.Scopes.TranscribeAudio.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                TranscribeAudio = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");


            api = GetApiSettings(Settings.Inference.Scopes.Image.Api);
            model = Settings.Inference.Scopes.Image.Model;
            timeout = Settings.Inference.Scopes.Image.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                Image = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");

            api = GetApiSettings(Settings.Inference.Scopes.SpellingCheck.Api);
            model = Settings.Inference.Scopes.SpellingCheck.Model;
            timeout = Settings.Inference.Scopes.SpellingCheck.TimeoutSeconds;

            if (api.Class.Equals(typeof(OpenAIClient).FullName))
                SpellingCheck = new OpenAIClient(_tracer, api, model, timeout);
            else
                throw new Exception($"Undefined Inference Client {api.Class}");
        }

        public void TraceModels()
        {
            void Append(string name, InferenceScopeSettings settings) =>
                _tracer.TraceEvent(Types.Models.Severity.Information, 0,
                    $"Inference={name}, mdl={settings.Model}, api={settings.Api}, src={settings.DataSource ?? "none"}, timeout={settings.TimeoutSeconds}s");

            Append(nameof(Settings.Inference.Scopes.DefaultChat), Settings.Inference.Scopes.DefaultChat);
            Append(nameof(Settings.Inference.Scopes.FinetuneChat), Settings.Inference.Scopes.FinetuneChat);
            Append(nameof(Settings.Inference.Scopes.LongContentChat), Settings.Inference.Scopes.LongContentChat);
            Append(nameof(Settings.Inference.Scopes.TextReviewChat), Settings.Inference.Scopes.TextReviewChat);
            Append(nameof(Settings.Inference.Scopes.Moderation), Settings.Inference.Scopes.Moderation);
            Append(nameof(Settings.Inference.Scopes.Audio), Settings.Inference.Scopes.Audio);
            Append(nameof(Settings.Inference.Scopes.TranscribeAudio), Settings.Inference.Scopes.TranscribeAudio);
            Append(nameof(Settings.Inference.Scopes.Image), Settings.Inference.Scopes.Image);
            Append(nameof(Settings.Inference.Scopes.SpellingCheck), Settings.Inference.Scopes.SpellingCheck);
        }

        private static InferenceApiSettings GetApiSettings(string id)
        {
            var api = Settings.Inference.Apis.FirstOrDefault(api => api.Id == id);
            return api ?? throw new Exception($"API settings was not found (id={id})");
        }
    }
}
