using System.Text.Json;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types
{
    public static class JsonTool
    {
        private readonly static JsonSerializerOptions _defaultOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        private static readonly JsonSerializerOptions JsonEnumOptions = new(_defaultOptions)
        {
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };

        public static T To<T>(string json, bool includeEnum = false)
        {
            return includeEnum ? JsonSerializer.Deserialize<T>(json, JsonEnumOptions) : JsonSerializer.Deserialize<T>(json, _defaultOptions);
        }

        public static object? To(string json, Type type, bool includeEnum = false)
        {
            return includeEnum ? JsonSerializer.Deserialize(json, type, JsonEnumOptions) : JsonSerializer.Deserialize(json, type, _defaultOptions);
        }

        public static string From<T>(T data, bool includeEnum = false)
        {
            return includeEnum ? JsonSerializer.Serialize(data, JsonEnumOptions) : JsonSerializer.Serialize(data, _defaultOptions);
        }

        public static string From(object data, Type type, bool includeEnum = false)
        {
            return includeEnum ? JsonSerializer.Serialize(data, type, JsonEnumOptions) : JsonSerializer.Serialize(data, type, _defaultOptions);
        }

        public static T Clone<T>(T data, bool includeEnum = false)
        {
            return To<T>(From(data, includeEnum), includeEnum);
        }

        public static D Copy<D, S>(S data, bool includeEnum = false)
        {
            return To<D>(From(data, includeEnum), includeEnum);
        }
    }
}
