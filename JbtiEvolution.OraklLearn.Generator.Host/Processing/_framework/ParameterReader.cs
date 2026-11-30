using System.Globalization;

namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    public static class ParameterReader
    {
        public static int GetIntParameter(IDictionary<string, string> parameters, string key)
        {
            ArgumentNullException.ThrowIfNull(parameters);

            if (parameters.TryGetValue(key, out var value) &&
                int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
                return result;

            throw new ArgumentException($"{key} parameter is not set or invalid.");
        }

        public static decimal GetDecimalParameter(IDictionary<string, string> parameters, string key)
        {
            ArgumentNullException.ThrowIfNull(parameters);

            if (parameters.TryGetValue(key, out var value) &&
                decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
                return result;

            throw new ArgumentException($"{key} parameter is not set or invalid.");
        }
    }
}
