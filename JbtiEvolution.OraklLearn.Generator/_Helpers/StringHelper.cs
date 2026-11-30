using JbtiEvolution.OraklLearn.Generator.Properties;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator
{
    public static class StringHelper
    {
        public static List<List<string>> SplitByEmptyLine(this string[] lines)
        {
            List<List<string>> result = [];
            List<string> currentGroup = [];

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    if (currentGroup.Count > 0)
                    {
                        result.Add([.. currentGroup]);
                        currentGroup.Clear();
                    }
                }
                else
                    currentGroup.Add(line);
            }

            if (currentGroup.Count > 0)
                result.Add(currentGroup);

            return result;
        }


        public static string GetInnerException(this Exception ex)
        {
            Exception cursor = ex;
            StringBuilder sb = new();

            sb.AppendLine(cursor.Message);

            int maxMsgLength = 32 * 1024; // 32kb
            int maxOutLength = 512 * 1024; // 512kb

            void AddLine(string line)
            {
                if (line.Length > maxMsgLength)
                    line = line[..maxMsgLength];

                if (sb.Length < maxOutLength)
                    sb.AppendLine(line);
                else
                {
                    ConsoleColor bckFg = Console.ForegroundColor;
                    ConsoleColor bckBg = Console.BackgroundColor;

                    try
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.BackgroundColor = ConsoleColor.White;

                        string text = "***** " + string.Format(Templates.ExceptionContentLengthExceeds, maxOutLength) + " *****";
                        sb.AppendLine(text);

                        Console.WriteLine(text);
                        Console.WriteLine(line);
                    }
                    finally
                    {
                        Console.ForegroundColor = bckFg;
                        Console.BackgroundColor = bckBg;
                    }
                }
            }


            if (cursor.StackTrace != null)
                AddLine($"[StackTrace] {cursor.StackTrace}");

            int index = 0;

            while (cursor.InnerException != null)
            {
                cursor = cursor.InnerException;
                index++;

                AddLine($"[{index}] [InnerMessage] {cursor.Message}");
                if (cursor.StackTrace != null)
                    AddLine($"[{index}] [StackTrace] {cursor.StackTrace}");

                sb.AppendLine();
            }

            return sb.ToString();
        }


        /// <summary>
        /// Extracts the content between ```[tag] and ```.
        /// Return null if the tag is not found or if there is no content between the tags.
        /// </summary>
        public static string ExtractFromMarkdownTag(this string text, string tag)
        {
            string pattern = @$"^```{Regex.Escape(tag)}[ \t]*\r?\n([\s\S]*)^```[ \t]*$";

            var match = Regex.Match(text, pattern, RegexOptions.Multiline | RegexOptions.Singleline);
            if (!match.Success)
                return null;

            var content = match.Groups[1].Value;
            return string.IsNullOrWhiteSpace(content) ? null : content.Trim();
        }

        /// <summary>
        /// Convert a string to a safe filename for all platforms.
        /// </summary>
        public static string ToSafeFilename(this string title, string extension, int maxLength = 120)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Input text required for safe filename conversion.");

            // Normalize to form D to split accent marks from base characters
            string normalized = title.Normalize(NormalizationForm.FormD);

            // Remove all non-ASCII chars (including accent marks), and restrict to valid filename chars
            StringBuilder sb = new StringBuilder();
            var invalidChars = Path.GetInvalidFileNameChars();

            foreach (char c in normalized)
            {
                if (c < 32) continue; // skip control chars

                // Only allow ASCII letters, digits, space, underscore, and non-invalid filename characters
                if (c <= 127 && Array.IndexOf(invalidChars, c) == -1)
                {
                    sb.Append(c);
                }
                else if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    // skip diacritics
                }
                else
                {
                    sb.Append('_');
                }
            }

            // Collapse runs of spaces/underscores
            string safe = Regex.Replace(sb.ToString(), @"[\s_]+", "_").Trim('_');

            // Remove trailing dots and spaces
            safe = safe.Trim().TrimEnd('.');

            // Enforce filename length (leave space for extension)
            int availableLength = maxLength - extension.Length;
            if (safe.Length > availableLength)
                safe = safe.Substring(0, availableLength);

            // Add extension if missing
            if (!safe.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                safe += extension;

            return safe;
        }
    }
}
