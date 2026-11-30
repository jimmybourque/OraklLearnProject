using Markdig.Syntax;
using PdfSharpCore.Drawing;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf
{
    internal static class StringHelper
    {
        public static bool TryGetValueFromTag(this HtmlBlock htmlBlock, string tag, out string? value)
        {
            string tag1 = $"<!--__{tag}__";
            const string tag2 = "-->";

            string html = htmlBlock.Lines.ToString().Trim();

            if (html.StartsWith(tag1))
            {
                value = html.Substring(tag1.Length, html.Length - tag1.Length - tag2.Length);
                return true;
            }

            value = null;
            return false;
        }

        /// <summary>
        /// Splits the text into lines that fit within maxWidth, preserving whole words.
        /// </summary>
        public static List<string> SplitTextByWidth(this string text, XGraphics graphics, XFont font, double maxWidth)
        {
            List<string> lines = [];
            if (string.IsNullOrWhiteSpace(text))
                return lines;

            // Keep explicit line breaks out of the words passed to PdfSharp.
            // Drawing a string containing a newline inside a fixed-height line
            // rectangle causes PdfSharp to paint the embedded lines on top of
            // the following calculated lines.
            string normalizedText = text.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] paragraphs = normalizedText.Split('\n');

            foreach (string paragraph in paragraphs)
            {
                if (string.IsNullOrWhiteSpace(paragraph))
                {
                    // Preserve blank lines from the editor as vertical space.
                    lines.Add(string.Empty);
                    continue;
                }

                List<string> currentLineWords = new();
                string[] words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                foreach (var word in words)
                {
                    string testLine = currentLineWords.Count == 0 ? word : string.Join(" ", currentLineWords) + " " + word;
                    double lineWidth = graphics.MeasureString(testLine, font).Width;

                    if (lineWidth <= maxWidth)
                        currentLineWords.Add(word);
                    else
                    {
                        if (currentLineWords.Count == 0)
                            // Case: This single word is longer than maxWidth; just put it on a new line.
                            lines.Add(word);
                        else
                        {
                            // Commit the current line, start new one with this word.
                            lines.Add(string.Join(" ", currentLineWords));
                            currentLineWords.Clear();
                            currentLineWords.Add(word);
                        }
                    }
                }

                if (currentLineWords.Count > 0)
                    lines.Add(string.Join(" ", currentLineWords));
            }

            return lines;
        }

        internal static List<string> SplitSentence(this string sentence, int maxLength)
        {
            List<string> result = [];
            if (sentence == null) return result;

            string[] words = sentence.Split(' ');
            string currentLine = "";

            foreach (string word in words)
            {
                // If the current word would push the line over the max length
                if ((currentLine.Length + word.Length + (currentLine.Length > 0 ? 1 : 0)) > maxLength)
                {
                    // Add current line to result and start a new line
                    if (currentLine.Length > 0)
                    {
                        result.Add(currentLine);
                        currentLine = "";
                    }
                }
                if (currentLine.Length > 0)
                {
                    currentLine += " ";
                }
                currentLine += word;
            }
            // Add any remaining text as a final line
            if (currentLine.Length > 0)
            {
                result.Add(currentLine);
            }

            return result;
        }

        public static void DrawJustifiedText(this string text, XGraphics graphic, XFont font, XBrush brush,
            double x, double y, double availableWidth, bool lastLine)
        {
            var words = text.Split(' ');
            if (lastLine)
            {
                // If only one word, just draw it left-aligned
                graphic.DrawString(text, font, brush, new XPoint(x, y));
                return;
            }

            // Measure width of all words (without spaces)
            double wordsWidth = 0;
            foreach (var word in words)
                wordsWidth += graphic.MeasureString(word, font).Width;

            // Calculate space to distribute between words
            int spacesCount = words.Length - 1;
            double spaceWidth = spacesCount > 0 ?
                (availableWidth - wordsWidth) / spacesCount : 0;

            // Draw each word separately with calculated spacing
            double currentX = x;
            foreach (var word in words)
            {
                graphic.DrawString(word, font, brush, new XPoint(currentX, y));
                currentX += graphic.MeasureString(word, font).Width + spaceWidth;
            }
        }
    }
}
