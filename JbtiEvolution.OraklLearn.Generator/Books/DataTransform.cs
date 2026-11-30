using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public static class DataTransform
    {
        /// <summary>
        /// Remove the unnecessary characters.
        /// </summary>
        private static string SimplifyText(string text)
        {
            if (text == null)
                return null;

            text = text.Trim();

            if (text.StartsWith('\'') || text.StartsWith('"'))
                text = text[1..];

            if (text.EndsWith('\'') || text.EndsWith('"'))
                text = text[..^1];

            return text.Trim();
        }

        /// <summary>
        /// Extract the list of sections and chapters from a text.
        /// - Sections start with *
        /// - Chapters start with !
        /// </summary>
        public static List<Section> BuildSections(string content)
        {
            // Extract the list of sections and chapters
            List<Section> sections = [];
            // Prompt trust-boundary markers may be echoed by the model. They are
            // transport delimiters, not part of the structure format.
            content = Regex.Replace(content ?? string.Empty, "</?untrusted-data>", string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            string[] lines = content.Split('\n');
            Section? cursor = null;

            int sectionIndex = 0;
            int chapterIndex = 0;

            Regex star = new("^\\*(?!\\*)");
            Regex exclamation = new("^\\!(?!\\!)");

            foreach (string line in lines)
            {
                string title = line.Trim();

                if (star.IsMatch(title))
                {
                    sectionIndex++;
                    cursor = new(title: SimplifyText(title[1..]), sectionIndex);
                    sections.Add(cursor);
                }
                else if (cursor == null)
                {
                    // Do nothing until the cursor has been initialized
                }
                else if (exclamation.IsMatch(title))
                {
                    chapterIndex++;
                    cursor.Chapters.Add(new(title: SimplifyText(title[1..]), chapterIndex));
                }
            }

            return sections;
        }
    }
}
