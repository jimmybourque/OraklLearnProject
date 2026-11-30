using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.API.Services
{
    internal sealed class ContentRevisionStore(AzBlobStorage storage)
    {
        private const int MaximumListedRevisions = 100;

        public bool TryCreate<T>(string kind, Guid contentId, int version, string title, string userId,
            bool wasPublished, ContentRevisionReason reason, int? restoredFromVersion, T content)
        {
            string path = GetPath(kind, contentId, version);
            var existsTracer = new LogTracer();
            bool? exists = storage.Exists(existsTracer, path);

            if (exists == true)
                return true;

            if (exists is null || existsTracer.Logs.Any(log => log.Severity == Severity.Error))
                return false;

            string json;

            try
            {
                json = JsonTool.From(new ContentRevisionEnvelope<T>
                {
                    Metadata = new ContentRevisionSummary
                    {
                        Version = version,
                        CreatedUtc = DateTimeOffset.UtcNow,
                        UserId = userId,
                        Title = title,
                        Reason = reason,
                        RestoredFromVersion = restoredFromVersion,
                        WasPublished = wasPublished
                    },
                    Content = content
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Unable to serialize revision {kind}/{contentId}/{version}: {ex.Message}");
                return false;
            }

            var tracer = new LogTracer();
            var reference = storage.WriteJson(tracer, path, json, overwrite: false);

            if (reference != null && !tracer.Logs.Any(log => log.Severity == Severity.Error))
                return true;

            // A retry or concurrent request may have created the immutable
            // snapshot after the existence check.
            var retryTracer = new LogTracer();
            return storage.Exists(retryTracer, path) == true;
        }

        public IReadOnlyList<ContentRevisionSummary>? List(string kind, Guid contentId)
        {
            var tracer = new LogTracer();
            List<string>? paths = storage.GetPrefixedList(tracer, GetPrefix(kind, contentId));

            if (paths == null || tracer.Logs.Any(log => log.Severity == Severity.Error))
                return null;

            var summaries = new List<ContentRevisionSummary>();

            foreach (string path in paths
                .OrderByDescending(value => value, StringComparer.OrdinalIgnoreCase)
                .Take(MaximumListedRevisions))
            {
                ContentRevisionEnvelope<JsonElement>? envelope = Read<JsonElement>(kind, contentId, GetVersion(path));

                if (envelope != null)
                    summaries.Add(envelope.Metadata);
            }

            return summaries
                .OrderByDescending(summary => summary.Version)
                .ToList();
        }

        public ContentRevisionEnvelope<T>? Read<T>(string kind, Guid contentId, int version)
        {
            if (version < 0)
                return null;

            string path = GetPath(kind, contentId, version);
            var existsTracer = new LogTracer();

            if (storage.Exists(existsTracer, path) != true)
                return null;

            var tracer = new LogTracer();
            string json = storage.ReadJson(tracer, path);

            if (string.IsNullOrWhiteSpace(json) ||
                tracer.Logs.Any(log => log.Severity == Severity.Error))
                return null;

            try
            {
                ContentRevisionEnvelope<T>? envelope = JsonTool.To<ContentRevisionEnvelope<T>>(json);

                if (envelope?.Metadata.Version != version)
                    return null;

                return envelope;
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"Unable to deserialize revision {kind}/{contentId}/{version}: {ex.Message}");
                return null;
            }
        }

        public bool TryWriteCurrent<T>(string path, T content)
        {
            string json;

            try
            {
                json = JsonTool.From(content);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Unable to serialize restored content {path}: {ex.Message}");
                return false;
            }

            var tracer = new LogTracer();
            var reference = storage.WriteJson(tracer, path, json, overwrite: true);
            return reference != null && !tracer.Logs.Any(log => log.Severity == Severity.Error);
        }

        private static string GetPrefix(string kind, Guid contentId) => $"{contentId:D}/revisions/{kind}/";

        private static string GetPath(string kind, Guid contentId, int version) => $"{GetPrefix(kind, contentId)}{version:D10}.json";

        private static int GetVersion(string path)
        {
            string fileName = Path.GetFileNameWithoutExtension(path);
            return int.TryParse(fileName, out int version) ? version : -1;
        }
    }
}
