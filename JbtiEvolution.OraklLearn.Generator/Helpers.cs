using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator
{
    public static class Helpers
    {
        private static readonly Random _randomizer = new(DateTime.Now.Millisecond);

        /// <summary>
        /// Returns a list of numbers between 0 and [count-1].
        /// The numbers are not repeated and are shuffled to be random.
        /// </summary>
        public static int[] RandomValues(int max)
        {
            HashSet<int> uniqueNumbers = [];

            while (uniqueNumbers.Count < max)
            {
                int number = _randomizer.Next(0, max);

                if (!uniqueNumbers.Any(u => u == number))
                    uniqueNumbers.Add(number);
            }

            return [.. uniqueNumbers];
        }

        /// <summary>
        /// Extracts the text between the ```json and ``` tags.
        /// </summary>
        public static bool CanExtractJsonPart(string json, out string? content)
        {
            //string pattern = @$"(```.*[\r\n]*)([\s\S]*?)(([\r\n]|\s)+```)";
            string pattern = @$"```json\s*([\s\S]*?)\s*```|(\{{[\s\S]*\}})";

            var regex = new Regex(pattern, RegexOptions.Multiline);
            var match = regex.Matches(json);

            if (match.Count == 1)
            {
                content = match![0].Groups[1].Value;

                if (string.IsNullOrWhiteSpace(content))
                    content = match![0].Groups[2].Value;

                return true;
            }

            content = null;
            return false;
        }
    }
}
