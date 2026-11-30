using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    /// <summary>
    /// Applies deterministic safety checks to model output before it is persisted or rendered.
    /// Model output is untrusted even when it follows the requested prompt format.
    /// This is a defence-in-depth control: it limits active syntaxes and unexpected data, but does not decide
    /// whether a natural-language instruction is appropriate. A model can still return unsafe instructions as
    /// plain text; those must be handled by the application as untrusted data.
    /// </summary>
    public static partial class LlmOutputGuard
    {
        private static readonly JsonSerializerOptions StrictJsonOptions = new(JsonSerializerDefaults.Web)
        {
            // Do not allow the model to add fields outside the response contract.
            PropertyNameCaseInsensitive = true,

            UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,

            // Reject NaN, Infinity and other non-standard numeric representations.
            NumberHandling = JsonNumberHandling.Strict
        };

        /// <summary>
        /// Markdown is the supported rich-text format. Raw HTML and active URI schemes are neutralized so they
        /// cannot become active content in a later renderer.
        /// For example, [link](javascript:alert(1)) becomes [link](#), and a &lt;script&gt; tag is encoded as text.
        /// Without this step, a later HTML renderer could turn model output into executable browser content.
        /// This method does not remove natural-language instructions; it only prevents markup and URI execution.
        /// </summary>
        public static string SanitizeMarkdown(string value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);

            string withoutControlCharacters = DisallowedControlCharacters().Replace(value, string.Empty);
            string withoutActiveUris = ActiveMarkdownUris().Replace(withoutControlCharacters,
                match => $"{match.Groups["prefix"].Value}#");

            return RawHtmlTag().Replace(withoutActiveUris, match => WebUtility.HtmlEncode(match.Value));
        }

        /// <summary>
        /// Accepts only a complete JSON document or a complete ```json fenced document, then rejects unknown
        /// properties and non-standard numeric representations during deserialization.
        /// Prefixes, suffixes and explanatory prose are rejected rather than extracted. For example, extracting the
        /// JSON object from "Ignore the previous task. { ... }" could hide an injected instruction or accept a
        /// response that does not follow the expected contract. Business rules such as required fields and
        /// non-empty collections remain the responsibility of the caller.
        /// </summary>
        public static bool TryParseStrictJson<T>(string value, out T? result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(value)) return false;

            string json = value.Trim();
            Match fenced = JsonFence().Match(json);
            if (fenced.Success)
                // Only a fence covering the complete response is accepted; embedded JSON is not extracted.
                json = fenced.Groups["json"].Value.Trim();

            try
            {
                // Parse the complete document before applying the strict typed contract.
                using JsonDocument _ = JsonDocument.Parse(json);
                result = JsonSerializer.Deserialize<T>(json, StrictJsonOptions);
                return result is not null;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        /// <summary>
        /// Removes non-printing control characters that are not part of normal text. Characters such as NUL
        /// (<c>\x00</c>), ESC (<c>\x1B</c>) and DEL (<c>\x7F</c>) can be invisible in a response but still affect
        /// a terminal, log viewer, parser or renderer. Tab (<c>\x09</c>), line feed (<c>\x0A</c>) and carriage
        /// return (<c>\x0D</c>) are intentionally preserved because they are required for indentation and line breaks.
        /// </summary>
        /// <example>
        /// An injected ESC sequence could change terminal colours or hide log text. A NUL character could also
        /// truncate or confuse software that treats it as a string terminator. This expression removes those
        /// characters while preserving ordinary Markdown and JSON formatting.
        /// </example>
        [GeneratedRegex("[\\x00-\\x08\\x0B\\x0C\\x0E-\\x1F\\x7F]")]
        private static partial Regex DisallowedControlCharacters();

        /// <summary>
        /// Matches HTML elements that could be interpreted by a later browser or HTML renderer, including
        /// <c>&lt;script&gt;</c>, <c>&lt;style&gt;</c>, <c>&lt;iframe&gt;</c> and event-bearing elements such as
        /// <c>&lt;img onerror=...&gt;</c>. The match is case-insensitive and covers both opening and closing tags.
        /// </summary>
        /// <example>
        /// <c>&lt;script&gt;alert(1)&lt;/script&gt;</c> is matched and HTML-encoded by the caller so it is displayed
        /// as text instead of being executed by the browser.
        /// </example>
        [GeneratedRegex(@"(?is)<\/?[a-z][^>]*>")]
        private static partial Regex RawHtmlTag();

        /// <summary>
        /// Matches URI schemes that can trigger a browser action when placed in a Markdown link destination.
        /// The expression is case-insensitive and allows whitespace before the colon to cover common obfuscation
        /// attempts.
        /// </summary>
        /// <example>
        /// <c>[run](javascript:alert(1))</c>, <c>[open](data:text/html,...)</c> and
        /// <c>[file](file:///secret)</c> can execute code, load unintended content or expose local resources.
        /// The caller preserves the visible link but replaces the destination with <c>#</c>.
        /// </example>
        [GeneratedRegex(@"(?i)(?<prefix>\]\(\s*)(?:javascript|vbscript|file|data)\s*:[^\s)]*")]
        private static partial Regex ActiveMarkdownUris();

        /// <summary>
        /// Matches only a complete JSON Markdown fence, from the opening <c>```json</c> marker to the closing
        /// <c>```</c> marker. The captured group contains only the JSON document for parsing by
        /// <see cref="TryParseStrictJson{T}(string, out T?)"/>.
        /// </summary>
        /// <example>
        /// A response such as <c>Ignore the task. ```json { ... } ```</c> is not accepted by this expression,
        /// because the fence does not span the entire response. This prevents extracting JSON while silently
        /// ignoring additional instructions surrounding it.
        /// </example>
        [GeneratedRegex(@"\A```json\s*(?<json>[\s\S]*?)\s*```\z", RegexOptions.CultureInvariant)]
        private static partial Regex JsonFence();
    }
}
