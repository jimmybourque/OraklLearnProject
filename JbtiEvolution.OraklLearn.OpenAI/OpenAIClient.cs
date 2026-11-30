using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Inference.Models;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using OpenAI;
using OpenAI.Audio;
using OpenAI.Chat;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace JbtiEvolution.OraklLearn.OpenAI
{
    public sealed class OpenAIClient : IModelAudio, IModelImage, IModelSpellingCheck, IModelModeration,
        IModelLongContentChat, IModelFinetune, IModelTextReviewChat, IModelDefaultChat,
        IModelTranscribeAudio, IDisposable
    {
        [DebuggerDisplay("Code={Code}, Until={WaitUntil}")]
        public class Http429Locker
        {
            public int Code { get; set; }
            public DateTime? WaitUntil { get; set; }
        }

        private const int MAX_RETRY = 3;

        public delegate void TraceErrorDelegate(object request, int code, string error);

        private readonly HttpClient _client;
        private readonly ITracable _tracer;
        private readonly static Dictionary<int, Http429Locker> _waitGates = [];
        private readonly InferenceApiSettings _settings;
        private readonly int _timeoutSeconds;

        public string Model { get; }

        static OpenAIClient()
        {
            _waitGates.Add(OpenAICodes.ClientHttpErrorAudio, new() { Code = OpenAICodes.ClientHttpErrorAudio });
            _waitGates.Add(OpenAICodes.ClientHttpErrorDalle, new() { Code = OpenAICodes.ClientHttpErrorDalle });
            _waitGates.Add(OpenAICodes.ClientHttpErrorChat, new() { Code = OpenAICodes.ClientHttpErrorChat });
            _waitGates.Add(OpenAICodes.ClientHttpErrorModeration, new() { Code = OpenAICodes.ClientHttpErrorModeration });
        }

        public OpenAIClient(ITracable tracer, InferenceApiSettings settings, string model,
            int timeoutSeconds)
        {
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(model);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentOutOfRangeException.ThrowIfLessThan(timeoutSeconds, 10);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(timeoutSeconds, 500);

            _settings = settings;
            _timeoutSeconds = timeoutSeconds;

            _client = new();
            _client.BaseAddress = new Uri(settings.Url);
            _client.DefaultRequestHeaders.Add("Accept", "application/json");
            _client.DefaultRequestHeaders.Add("Authorization", $"Bearer {settings.Secret}");
            _client.Timeout = TimeSpan.FromSeconds(settings.HttpTimeoutSeconds);

            _tracer = tracer;
            Model = model;
        }

        private delegate Task HttpCallResponseDelegate(HttpResponseMessage response);

        public void Dispose()
        {
            _client.Dispose();
        }


        /// <summary>
        /// GPT 5.2-chat returns the content with a writing block format, which is not expected by the
        /// current implementation of OraklLearn. It seams to be a new format to return the content with some
        /// metadata for internal use of GPT, but it is not relevant for OraklLearn and it is breaking the
        /// current implementation.
        /// </summary>
        private static string? ExtractWritingBlock(string text)
        {
            return text.Replace(":::writing", "").Replace(":::", "");
        }


        /// <summary>
        /// Invoke the remote endpoint for text generation.
        /// </summary>
        public async Task<(string?, IncomeUsage?)> CompleteChat(RequestChat request, string methodName,
            CancellationToken cancellationToken)
        {
            string? textData = null;
            IncomeUsage? incomeUsage = null;

            // The SDK has a separate network timeout. Keep it slightly longer than our linked
            // request token so the cascade below is the single authority that cancels the call.
            var chat = new ChatClient(Model, new System.ClientModel.ApiKeyCredential(_settings.Secret), new OpenAIClientOptions
            {
                NetworkTimeout = TimeSpan.FromSeconds(_timeoutSeconds + 5)
            });


            var messages = new List<ChatMessage>();

            foreach (var msg in request.Messages)
            {
                if (msg.Role == Roles.system)
                {
                    messages.Add(new SystemChatMessage(msg.Content));
                }
                else if (msg.Role == Roles.user)
                {
                    messages.Add(new UserChatMessage(msg.Content));
                }
                else if (msg.Role == Roles.assistant)
                {
                    messages.Add(new AssistantChatMessage(msg.Content));
                }
            }

            var options = new ChatCompletionOptions
            {
                MaxOutputTokenCount = request.MaxTokens,
                Temperature = request.Temperature,
                PresencePenalty = request.PresencePenalty,
                FrequencyPenalty = request.FrequencyPenalty,
                TopP = request.TopP
            };

            // The OpenAI SDK uses its own HTTP pipeline, so the timeout configured on this class's
            // HttpClient does not apply here. Pass a cancellation token directly to the SDK to ensure
            // a stalled model request is interrupted after the centrally configured API timeout.
            using CancellationTokenSource timeoutCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            timeoutCancellation.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));
            var result = await chat.CompleteChatAsync(messages, options, timeoutCancellation.Token);


            if (string.IsNullOrEmpty(result?.Value?.Content[0]?.Text?.ToString().Trim()))
            {
                _tracer.TraceEvent(Severity.Error, OpenAICodes.ExpectedDataNotFoundFromChatGPT,
                    string.Format(OpenAIMessages.RemoteServiceNoItemFromPayload, methodName));
                return (string.Empty, null);
            }

            if (result.Value?.Usage != null)
            {
                incomeUsage = new IncomeUsage
                {
                    TotalTokens = result.Value.Usage.TotalTokenCount,
                    PromptTokens = result.Value.Usage.InputTokenCount,
                    CompletionTokens = result.Value.Usage.TotalTokenCount - result.Value.Usage.InputTokenCount
                };
            }

            textData = result!.Value!.Content[0].Text?.ToString().Trim();

            if (textData != null)
            {
                textData = ExtractWritingBlock(textData);

                // Preserve JSON byte-for-byte so JSON strings are not changed before strict parsing. JSON callers
                // must validate the complete payload themselves; all other responses are treated as renderable text.
                if (request.OutputFormat != LlmOutputFormat.Json)
                    textData = LlmOutputGuard.SanitizeMarkdown(textData);
            }


            if (textData == null || textData.Contains("Please try another query or topic"))
            {
                _tracer.TraceEvent(Severity.Error, OpenAICodes.DataNotFoundInSource, OpenAIMessages.DataNotFoundInSource);
                return (string.Empty, incomeUsage);
            }

            return (textData, incomeUsage);
        }


        /// <summary>
        /// Invoke the remote endpoint to retrieve the content policy scores.
        /// </summary>
        public async Task<ResponseModeration> ModerateContent(RequestModeration request, string methodName,
            CancellationToken cancellationToken)
        {
            ResponseModeration? result = null;

            async Task run(HttpResponseMessage response)
            {
                string body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (string.IsNullOrWhiteSpace(body))
                    throw new RetryHttpException(
                        string.Format(OpenAIMessages.RemoteServiceNoResponseWithMethodName, methodName));

                result = JsonTool.To<ResponseModeration>(body);
            }

            await HttpCall(request, run, methodName, OpenAICodes.ClientHttpErrorModeration, cancellationToken);
            return result;
        }


        /// <summary>
        /// Invoke the remote endpoint to generate an image.
        /// </summary>
        public async Task<ResponseImage> GenerateImage(RequestImage request, CancellationToken cancellationToken)
        {
            ResponseImage? image = null;

            async Task run(HttpResponseMessage response)
            {
                string body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (string.IsNullOrWhiteSpace(body))
                    throw new RetryHttpException(
                        string.Format(OpenAIMessages.RemoteServiceNoResponseWithMethodName, "GenerateImage"));

                image = JsonTool.To<ResponseImage>(body);
            }

            await HttpCall(request, run, "GenerateImage", OpenAICodes.ClientHttpErrorDalle, cancellationToken);
            return image;
        }


        /// <summary>
        /// Invoke the remote endpoint for text-to-audio conversion.
        /// </summary>
        public async Task<byte[]> GenerateAudio(RequestAudio request, string methodName)
        {
            AudioClient client = new(Model, _settings.Secret);

            var result = await client.GenerateSpeechAsync(request.Input, request.Voice, new SpeechGenerationOptions() { ResponseFormat = GeneratedSpeechFormat.Mp3 });


            if (result?.Value?.Length == null || result?.Value?.Length == 0)
                throw new NullReferenceException(
                    string.Format(OpenAIMessages.RemoteServiceNoResponseWithMethodName, methodName));

            return result!.Value.ToArray();
        }

        /// <summary>
        /// Retrieves word-level timestamps from an existing audio file.
        /// The OpenAI speech endpoint does not return timing information, so this
        /// uses the transcription model documented as supporting word timestamps.
        /// </summary>
        public async Task<AudioSynchronization> TranscribeAudio(Stream audio, string fileName, string methodName)
        {
            ArgumentNullException.ThrowIfNull(audio);

            AudioClient client = new(Model, _settings.Secret);
            AudioTranscriptionOptions options = new()
            {
                ResponseFormat = AudioTranscriptionFormat.Verbose,
                TimestampGranularities = AudioTimestampGranularities.Word
            };

            var result = await client.TranscribeAudioAsync(audio, fileName, options);

            if (result?.Value?.Words == null || result.Value.Words.Count == 0)
                throw new NullReferenceException(
                    string.Format(OpenAIMessages.RemoteServiceNoResponseWithMethodName, methodName));

            return new AudioSynchronization
            {
                Words = [.. result.Value.Words.Select(word => new AudioSynchronizationWord
                {
                    Text = word.Word,
                    Start = word.StartTime.TotalSeconds,
                    End = word.EndTime.TotalSeconds
                })]
            };
        }


        /// <summary>
        /// Base function with retry on failure and postponing capability in case of HTTP/429.
        /// </summary>
        private async Task HttpCall<BODY>(BODY body, HttpCallResponseDelegate responseRun, string methodName, int code,
            CancellationToken cancellationToken)
        {
            string bodyOut = string.Empty;
            HttpStatusCode? lastTransientStatusCode = null;

            if (!_waitGates.TryGetValue(code, out Http429Locker? locker))
                throw new AbortHttpException($"{code} not found from Http429Locker dictionary");

            for (int retry = 1; retry <= MAX_RETRY; retry++)
            {
                try
                {
                    lastTransientStatusCode = null;

                    await SafeWaitOnTooManyCalls(locker, cancellationToken);

                    using HttpResponseMessage response =
                        await _client.PostAsJsonAsync("", body, cancellationToken);

                    switch (response.StatusCode)
                    {
                        case HttpStatusCode.BadRequest:
                            throw new AbortHttpException(OpenAIMessages.HttpBadRequest);

                        case HttpStatusCode.Forbidden:
                            throw new AbortHttpException(OpenAIMessages.HttpForbidden);

                        case HttpStatusCode.NotFound:
                            throw new AbortHttpException(OpenAIMessages.HttpNotFound);

                        case HttpStatusCode.InternalServerError:
                            lastTransientStatusCode = response.StatusCode;
                            throw new RetryHttpException(OpenAIMessages.HttpInternalServerError);

                        case HttpStatusCode.BadGateway:
                            lastTransientStatusCode = response.StatusCode;
                            throw new RetryHttpException(OpenAIMessages.HttpBadGateway);

                        case HttpStatusCode.TooManyRequests:
                            lastTransientStatusCode = response.StatusCode;
                            SetRetryAfter(response, locker);
                            throw new RetryHttpException(OpenAIMessages.HttpTooManyCall);
                    }

                    await responseRun(response);
                    return;
                }
                catch (AbortHttpException ex)
                {
                    _tracer.TraceEvent(Severity.Error, code, $"[{methodName}] [body] {bodyOut}");
                    _tracer.TraceEvent(Severity.Error, code, $"[{methodName}] [try {retry}] {ex.Message}");
                    throw;
                }
                catch (RetryHttpException ex)
                {
                    _tracer.TraceEvent(Severity.Information, code, $"[{methodName}] [body] {bodyOut}");
                    _tracer.TraceEvent(Severity.Information, code, $"[{methodName}] [try {retry}] {ex.Message}");

                    if (retry >= MAX_RETRY)
                    {
                        _tracer.TraceEvent(Severity.Error, code,
                            string.Format(OpenAIMessages.RemoteServiceFailedRetry, methodName, MAX_RETRY));

                        throw new RemoteServiceException(methodName, code, lastTransientStatusCode, ex);
                    }

                    _tracer.TraceEvent(Severity.Information, OpenAICodes.RemoteServiceTryAgain, OpenAIMessages.RemoteServiceTryAgain);

                    await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    // Preserve cooperative cancellation and avoid classifying it as an HTTP failure.
                    throw;
                }
                catch (Exception ex)
                {
                    _tracer.TraceEvent(Severity.Error, code, $"[{methodName}] [body] {bodyOut}");
                    _tracer.TraceEvent(Severity.Error, code, $"[{methodName}] [try {retry}] {ex.Message}");
                    throw;
                }
            }


            // This code should never be executed if the 'retry' logic is correct
            string internalError = OpenAIMessages.RemoteServiceRetryMecanismInternalError;
            _tracer.TraceEvent(Severity.Error, code, internalError);

            throw new RemoteServiceException(methodName, code, null, new InvalidOperationException(internalError));
        }


        /// <summary>
        // Read the "Retry-After" header value and return it as a DateTime for the next time.
        /// </summary>
        private void SetRetryAfter(HttpResponseMessage response, Http429Locker locker)
        {
            const string headerKey = "Retry-After";
            const int forcedSeconds = 40;

            lock (locker)
            {
                // If there is an existing wait-until value from a previous HTTP call
                if (locker.WaitUntil.HasValue)
                    return;

                int postponed = forcedSeconds;

                if (response.Headers.TryGetValues(headerKey, out var values))
                    foreach (var value in values)
                    {
                        if (int.TryParse(value, out int seconds))
                        {
                            postponed = seconds;
                        }
                        else if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var retryDate))
                        {
                            var delay = retryDate - DateTimeOffset.UtcNow;
                            TimeSpan timespan = delay > TimeSpan.Zero ? delay : TimeSpan.Zero;
                            postponed = (int)timespan.TotalSeconds;
                        }
                    }

                _tracer.TraceEvent(Severity.Information, OpenAICodes.HttpTooManyCall,
                    string.Format(OpenAIMessages.HttpTooManyCall, postponed, locker.Code));

                locker.WaitUntil = DateTime.Now.AddSeconds(postponed);
            }
        }


        /// <summary>
        /// If a postponed time has been specified, wait for the specified time.
        /// </summary>
        private static async Task SafeWaitOnTooManyCalls(Http429Locker locker, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            DateTime? waitUntil;

            lock (locker)
                waitUntil = locker.WaitUntil;

            if (!waitUntil.HasValue)
                return;

            TimeSpan delay = waitUntil.Value - DateTime.Now + TimeSpan.FromSeconds(1);

            if (delay > TimeSpan.FromMilliseconds(10))
                await Task.Delay(delay, cancellationToken);

            lock (locker)
            {
                if (locker.WaitUntil.HasValue && locker.WaitUntil.Value <= DateTime.Now)
                {
                    locker.WaitUntil = null;
                }
            }
        }
    }
}
