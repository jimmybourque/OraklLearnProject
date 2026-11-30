using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Rendering;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Renderers.Html
{
    public class BookHtmlRender() : IBookRenderable
    {
        private class StructKeyPair(string key, string value)
        {
            public string Key { get; set; } = key;
            public string Value { get; set; } = value;
        }

        private const string NEW_LINE_MARKUP = "<NEWLINEMARKUP>";
        private readonly List<string> _knownAcronyms = [];

        public string FileExtension { get { return ObjectExtensions.ReleasedMarkdown; } }
        public string ContentType { get { return "application/json"; } }


        public byte[] RenderOutput(Guid jobId, Book book)
        {
            ArgumentNullException.ThrowIfNull(book);

            Thread.CurrentThread.CurrentUICulture = new CultureInfo(book.Language);

            EnsureBookIndexes(book);

            foreach (var section in book.Sections)
                foreach (var chapter in section.Chapters)
                    chapter.Content = ChapterFormatHtmlStyle(chapter.Content!);

            string json = JsonTool.From(book);
            return Encoding.UTF8.GetBytes(json);
        }


        private static void EnsureBookIndexes(Book book)
        {
            int isection = -1;
            int ichapter = -1;

            foreach (var section in book.Sections)
            {
                isection++;
                section.Index = isection;

                foreach (var chapter in section.Chapters)
                {
                    ichapter++;
                    chapter.Index = ichapter;
                }
            }
        }


        private static string LoadContent(string filename)
        {
            string exeAssembly = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location!)!;
            string filePath = Path.Combine(exeAssembly!, "Templates", filename);
            return File.ReadAllText(filePath);
        }


        private string ChapterFormatHtmlStyle(string content)
        {
            _knownAcronyms.Clear();

            // > Format code snippets and data structures.
            // We modify the block of code and data structures (c#, json, xml, etc.) with an ID. We keep the
            // HTML with the text of this block outside the content. This way, we can format the content that
            // is not a block. Cached blocks will be restored in the content after the rest of the formatting.
            List<StructKeyPair> structures = [];
            FormatHtmlStyleCodeSource(ref content, ref structures);
            

            // > Format headers, subsections, etc.
            List<string> lines = [.. content.Split('\n')];

            // > Remove empty lines at the end of chapter
            //   They are unnecessary.
            for (var i = lines.Count - 1; i >= 0; i--)
                if (lines[i] == string.Empty)
                    lines.RemoveAt(i);
                else
                    break;


            lines = lines.Select(l => l + NEW_LINE_MARKUP).ToList();

            StringBuilder sb = new();

            foreach (string line in lines)
                sb.AppendLine(FormatHtmlStyleLine(line));

            content = $"{sb}<br>";


            // > Restore the code and data structure blocks
            foreach (var keyPair in structures)
                content = content.Replace(keyPair.Key, keyPair.Value);

            content = content.Replace(NEW_LINE_MARKUP, "<br>");


            // Remove the <br> following when a <h?> is defined
            const string brReplace = @"(<[h|H][1-6]>.*<\/h[1-6]>[\r\n]*)(<br[ ]?[\/]?>)";

            content = Regex.Replace(content, brReplace,
                match =>
                {
                    return match.Groups[1].Value;
                }, RegexOptions.Multiline);

            return content;
        }


        private static void FormatHtmlStyleCodeSource(ref string content, ref List<StructKeyPair> structures)
        {
            string pattern = @$"(```(.*)[\r\n]*)([\s\S]*?)(([\r\n]|\s)+```)";

            var regex = new Regex(pattern, RegexOptions.Multiline);
            var match = regex.Matches(content);

            if (match.Count == 0)
                return;

            foreach (Match m in match)
            {
                if (m.Groups.Count != 6)
                {
#if DEBUG
                    throw new Exception("Should never occurs. This validation is just to ensure ");
#else
                    break;
#endif
                }

                string original = m.Groups[3].Value;
                string adapted = original.Replace("#", "&num;")
                    .Trim(['\r', '\n']);

                StructKeyPair[] replacements = [
                    new StructKeyPair("&", "&amp;"),
                    new StructKeyPair("<", "&lt;"),
                    new StructKeyPair(">", "&gt;")
                ];

                foreach (var replacement in replacements)
                    adapted = adapted.Replace(replacement.Key, replacement.Value);

                // Create line numbers according to the number of source code lines.
                int linesCount = Regex.Matches(adapted, "\n", RegexOptions.Multiline).Count;
                string lines = "";

                for (int l = 1; l <= linesCount + 1; l++)
                    lines = $"{lines}{l}\r\n";

                // Insert the content of the code block
                string modified = LoadContent("SourceCodeTemplate.html")
                    .Replace("%HEADER%", m.Groups[2].Value)
                    .Replace("%NUMBERS%", lines)
                    .Replace("%CONTENT%", adapted);

                // We remove the text block and store it in cache.
                string key = $"%%%{structures.Count + 1}%%%";

                content = content.Replace(m.Value, key);
                structures.Add(new(key, modified));
            }
        }


        private string FormatHtmlStyleLine(string line)
        {
            string headerLevel6 = @"^(######.*)";
            string headerLevel5 = @"^(#####.*)";
            string headerLevel4 = @"^(####.*)";
            string headerLevel3 = @"^(###.*)";
            string headerLevel2 = @"^(##.*)";
            string headerLevel1 = @"^(#.*)";
            string Italic = @"(\*([^*]+?)\*)|(_([^_]+?)_)";
            string bold = @"(\*\*([^*]+?)\*\*)|(__([^_]+?)__)";
            string note = @"\`([^\`]*)`";
            string splitters = @"(\n*---\n*)|(\n*___\n*)|(\n*\*\*\*\n*)";
            string strike = @"(~~(.*?)~~)";
            string acronym = @"(\[\[acr def=)(.*?)(\]\])(.*?)(\[\[\/acr]])";

            // Line of text starting with ###### displayed as H6
            // Example: ###### Title\n
            line = Regex.Replace(line, headerLevel6,
                match => $"<span class=\"custom-h6 text\">{match.Value}</span>"
                        .Replace("######", "")
                        .Replace(NEW_LINE_MARKUP, "").Trim());

            // Line of text starting with ##### displayed as H5
            // Example: ##### Title\n
            line = Regex.Replace(line, headerLevel5,
                match => $"<span class=\"custom-h5 text\">{match.Value}</span>"
                        .Replace("#####", "")
                        .Replace(NEW_LINE_MARKUP, "").Trim());

            // Line of text starting with #### displayed as H4
            // Example: #### Title\n
            line = Regex.Replace(line, headerLevel4,
                match => $"<span class=\"custom-h4 text\">{match.Value}</span>"
                        .Replace("####", "")
                        .Replace(NEW_LINE_MARKUP, "").Trim());

            // Line of text starting with ### displayed as H3
            // Example: ### Title\n
            line = Regex.Replace(line, headerLevel3,
               match => $"<span class=\"custom-h3 text\">{match.Value}</span>"
                        .Replace("###", "")
                        .Replace(NEW_LINE_MARKUP, "").Trim());

            // Line of text starting with ## displayed as H2
            // Example: ## Title\n
            line = Regex.Replace(line, headerLevel2,
               match => $"<span class=\"custom-h2 text\">{match.Value}</span>"
                        .Replace("##", "")
                        .Replace(NEW_LINE_MARKUP, "").Trim());

            // Line of text starting with # displayed as H1
            // Example: # Title\n
            line = Regex.Replace(line, headerLevel1,
               match => $"<span class=\"custom-h1 text\">{match.Value}</span>"
                        .Replace("#", "")
                        .Replace(NEW_LINE_MARKUP, "").Trim());

            // Text between ** or __ is displayed in bold and dark gray
            // Example: **bold text**
            line = Regex.Replace(line, bold,
               match => $"<span class=\"text\" style=\"color: #565656; font-weight: bold; \">{match.Value}</span>"
                        .Replace("**", "").Trim());

            // Texts between * or _ are displayed in italic
            // Example: *italic text*
            line = Regex.Replace(line, Italic,
               match => $"<span class=\"text\" style=\"font-style: italic; \">{match.Value}</span>"
                        .Replace("*", "").Trim());

            // Texts between ~~ are displayed as strikethrough
            // Example: ~~strikethrough text~~
            line = Regex.Replace(line, strike,
               match => $"<span class=\"text\" style=\"text-decoration: line-through; \">{match.Value}</span>"
                        .Replace("~~", "").Trim());

            // Removal of text separators '---', '___', '***'
            // Example: ---\n
            line = Regex.Replace(line, splitters, match => "");

            line = Regex.Replace(line, note,
                match =>
                {
                    string value = match.Groups[1].Value
                        .Replace("&", "&amp;") // Preserve the display of characters <, >, and &
                        .Replace("<", "&lt;")
                        .Replace(">", "&gt;");

                    return $" <span style=\"font-style: italic; \">{value}</span> ";
                });

            // Display the definition of an acronym in a hint
            line = Regex.Replace(line, acronym,
                match =>
                {
                    string definition = match.Groups[2].Value;
                    string code = match.Groups[4].Value;

                    if (code.StartsWith("'")) code = code[1..];
                    if (code.StartsWith("\"")) code = code[1..];
                    if (code.EndsWith("'")) code = code[..^1];
                    if (code.EndsWith("\"")) code = code[..^1];

                    string key = SimpleText(code);
                    if (key.Equals(SimpleText(definition)))
                        return code;

                    if (_knownAcronyms.Any(a => a.Equals(key)))
                        return code;

                    _knownAcronyms.Add(key);

                    const string span = "<span class=\"acronymtooltip\">%CODE%<div class=\"acronymtooltiptext\">%HINT%</div></span>";
                    return span.Replace("%CODE%", code).Replace("%HINT%", definition);
                });

            return line;
        }


        /// <summary>
        /// Convert the text to lowercase, without accents, and without special markings.
        /// </summary>
        private static string SimpleText(string input)
        {
            return new string(input
                .ToLowerInvariant()
                .Normalize(NormalizationForm.FormD) // Decompose into base characters and diacritical marks
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray())
                .Normalize(NormalizationForm.FormC); // Recompose into the canonical form
        }
    }
}
