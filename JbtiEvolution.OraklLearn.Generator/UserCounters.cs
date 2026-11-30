using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Generator
{
    [DebuggerDisplay("UserId={UserId}, Counters={Counters.Count}")]
    public class UserCounters
    {
        [Obsolete("This constructor is reserved for serialization", true)]
        public UserCounters() { }

        public UserCounters(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentNullException(userId);

            UserId = userId;
        }

        [JsonPropertyName("userId")]
        public string UserId { get; set; }

        [JsonPropertyName("counters")]
        public List<UserStatCounter> Counters { get; set; } = [];

        public bool CanIncrement(string key, int maximum, int history)
        {
            var counter = Counters.FirstOrDefault(c => c.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

            if (counter == null)
            {
                counter = new UserStatCounter(key, maximum, history);
                Counters.Add(counter);
            }
            else
            {
                counter.Maximum = maximum;
                counter.History = history;
            }

            return counter.CanInc();
        }

        public void CleanHistory()
        {
            Counters.ForEach(c => c.CleanHistory());
        }

        /// <summary>
        /// Return user-related statistics
        /// </summary>
        public static bool CanIncrement(string userId, IStorage storage, ITracable tracer, string key, ProcessorLimit[] limits)
        {
            if (!ProfileIdentity.TryParseStorageKey(userId, out ProfileIdentity identity))
                throw new ArgumentException("Profile identity must be a valid tenantId-objectId key.", nameof(userId));

            string id = $"{ObjectExtensions.ProfileStorage_StatistiquePrefix}/{identity.StorageKey}.json";

            UserCounters counters;
            string? eTag = null;

            bool? fileExists = storage.Exists(tracer, id);
            if (fileExists != true)
            {
                // A null result means that the storage existence check failed.
                // It must not be interpreted as an absent counter file.
                if (fileExists == null || tracer.HasError)
                    return false;

                counters = new UserCounters(userId);
            }
            else
            {
                ETagJsonStorage? stored = storage.ReadJsonWithETag(tracer, id);
                if (stored == null || tracer.HasError)
                {
                    // The file was confirmed to exist, so a failed read is a
                    // storage error, not a request to create a new counter.
                    return false;
                }

                counters = JsonTool.To<UserCounters>(stored.Json)
                    ?? throw new JsonException($"The user counters document '{id}' is null.");
                eTag = stored.ETag;
            }


            var limit = limits.FirstOrDefault(l => l.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (limit == null)
            {
                tracer.TraceEvent(Severity.Error, SystemCodes.ProcessorLimitNotFound,
                    SystemCodesMessages.ProcessorLimitNotFound);
                return false;
            }

            counters.CleanHistory();

            if (!counters.CanIncrement(key, limit.Daily, limit.History))
            {
                tracer.TraceEvent(Severity.Error, SystemCodes.MaximumDailyReached,
                    SystemCodesMessages.MaximumDailyReached);
                return false;
            }

            string json = JsonTool.From(counters);
            IStorageReference? reference = eTag == null
                ? storage.WriteJson(tracer, id, json, overwrite: false) // Create the new file
                : storage.WriteJsonIfMatch(tracer, id, json, eTag); // Overwrite the existing file if the ETag matches

            if (reference != null)
                return true;

            // The counter was not persisted; do not consume the quota in memory.
            return false;
        }
    }

    [DebuggerDisplay("Key={Key}, Values={Values.Count}, Maximum={Maximum}")]
    public class UserStatCounter
    {
        [Obsolete("This constructor is reserved for serialization", true)]
        public UserStatCounter() { }

        public UserStatCounter(string key, int maximum, int history)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            Key = key;
            Maximum = maximum;
            History = history;
        }

        [JsonPropertyName("key")]
        public string Key { get; set; }

        [JsonPropertyName("values")]
        public List<UserStatValue> Values { get; set; } = [];

        [JsonPropertyName("maximum")]
        public int Maximum { get; set; }

        [JsonPropertyName("history")]
        public int History { get; set; }

        public bool CanInc()
        {
            int timestamp = GetTimestamp(DateTime.Now);
            var value = Values.FirstOrDefault(v => v.TimeStamp.Equals(timestamp));

            if (value == null)
            {
                value = new UserStatValue(timestamp);
                Values.Add(value);
            }

            if (value.Value >= Maximum)
                return false;

            value.Value += 1;
            return true;
        }

        public void CleanHistory()
        {
            DateTime h = DateTime.Now.AddDays(-History);
            Values = Values.Where(v => v.TimeStamp >= GetTimestamp(h)).ToList();
        }

        private int GetTimestamp(DateTime ts) => (ts.Year * 10000) + (ts.Month * 100) + ts.Day;
    }

    [DebuggerDisplay("TimeStamp={TimeStamp}, Value={Value}")]
    public class UserStatValue
    {
        [Obsolete("This constructor is reserved for serialization", true)]
        public UserStatValue() { }

        public UserStatValue(int timeStamp)
        {
            TimeStamp = timeStamp;
        }

        [JsonPropertyName("timeStamp")]
        public int TimeStamp { get; set; }

        [JsonPropertyName("value")]
        public int Value { get; set; }
    }
}
