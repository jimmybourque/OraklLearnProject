namespace JbtiEvolution.OraklLearn.Generator
{
    internal static class Helpers
    {
        public static int CountOccurrences(string? text, string key)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(key))
                return 0;

            int count = 0;
            int index = 0;

            while ((index = text.IndexOf(key, index, StringComparison.OrdinalIgnoreCase)) != -1)
            {
                count++;
                index += key.Length; // Move past the current match
            }

            return count;
        }
    }
}
