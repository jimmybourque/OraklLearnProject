using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Text;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator
{
    internal static class TextBlockSplitterHelper
    {
        /// <summary>
        /// Markers of the HEADER returned by ChatGPT
        /// </summary>
        private static string[] _headers = [@"^# ", @"^## ", @"^### ", @"^#### ", @"^##### ", @"^##### "];

        public static string[] ExtractBlocks(string text, int blockLen, ITracable tracer)
        {
            if (text.Length < blockLen)
                return [text];

            try
            {
                int blockCount = CountBlocks(text, blockLen);
                string[] lines = text.Split("\n");

                if (CanSplitBlocks(lines, blockCount, out List<int> endingIndexes))
                {
                    string[] blocks = ExtractDataBlocks(lines, endingIndexes);
                    return blocks.Select(b => RemoveMarkups(b)).Where(b => b != null && b.Length > 1).ToArray();
                }

                throw new Exception("The separation of the text into blocks failed; no separation markers were found.");
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error, SystemCodes.ExtractBlocksException, ex.Message);

                if (ex.InnerException != null)
                    tracer.TraceEvent(Severity.Error, SystemCodes.ExtractBlocksException, ex.InnerException.Message);

                return null;
            }
        }

        /// <summary>
        /// Remove the style markers returned by ChatGPT.
        /// </summary>
        private static string RemoveMarkups(string text)
        {
            string[] lines = text.Split('\n');

            for (int l = 0; l < lines.Length; l++)
                for (int i = _headers.Length - 1; i >= 0; i--)
                    lines[l] = Regex.Replace(lines[l], _headers[i], "");

            text = string.Join('\n', lines);
            return text;
        }

        /// <summary>
        /// Separate the lines according to the end-of-line indices of each block.
        /// </summary>
        private static string[] ExtractDataBlocks(string[] lines, List<int> endingIndexes)
        {
            List<StringBuilder> blocks = [];

            StringBuilder buffer = new();
            blocks.Add(buffer);

            for (int i = 0; i < lines.Length; i++)
            {
                buffer.AppendLine(lines[i]);

                if (endingIndexes.Any(e => e == i))
                {
                    buffer = new();
                    blocks.Add(buffer);
                }
            }

            return blocks.Select(b => b.ToString()).ToArray();
        }

        /// <summary>
        /// Search for the end lines of each block.
        /// </summary>
        private static bool CanSplitBlocks(string[] lines, int blocks, out List<int> endingIndexes)
        {
            int blockLen = lines.Length / blocks;

            endingIndexes = [];

            for (int i = 0; i < blocks - 1; i++)
            {
                // Determine the line position to perform the search
                int cursor = ((i + 1) * blockLen) - 1;

                // We search in the previous lines...
                if (CanFindPriorLineOfSection(lines, cursor, out int pindex))
                    endingIndexes.Add(pindex);
                // Otherwise, we look for a previous empty line...
                else if (CanFindPriorEmptyLine(lines, cursor, out int peindex))
                    endingIndexes.Add(peindex);
                // Otherwise, in the following lines...
                else if (CanFindNextLineOfSection(lines, cursor, out int nindex))
                    endingIndexes.Add(nindex);
                // Otherwise, in the following lines...
                else if (CanFindPriorNextLine(lines, cursor, out int neindex))
                    endingIndexes.Add(neindex);
                else
                    // Block separator not found!
                    return false;
            }

            // Check if all blocks have been found
            // We should find [blocks - 1] since the end block counts as one block.
            return endingIndexes.Count == blocks - 1;
        }

        /// <summary>
        /// Search for a paragraph separator.
        /// The index is the end of the previous block.
        /// </summary>
        private static bool CanFindPriorEmptyLine(string[] lines, int cursor, out int index)
        {
            int min = cursor - 20 > 0 ? cursor - 20 : 0;

            // Make sure the new line is weel detected.
            // This is to prevent any mismatch weither the original text has been generated on Windows or Linux machine.
            for (int i = cursor; i > min; i--)
                if (string.IsNullOrEmpty(lines[i]) || 
                    lines[i] == "\r" || lines[i] == "\r\n" || lines[i] == Environment.NewLine)
                {
                    // Return the previous line that represents the end of the previous block.
                    index = i - 1;
                    return true;
                }

            index = -1;
            return false;
        }

        /// <summary>
        /// Search for a paragraph separator.
        /// The index is the end of the previous block.
        /// </summary>
        private static bool CanFindPriorNextLine(string[] lines, int cursor, out int index)
        {
            int max = cursor + 10 > lines.Length - 1 ? lines.Length - 1 : cursor + 10;

            for (int i = cursor; i < max; i++)
                if (string.IsNullOrEmpty(lines[i]))
                {
                    // Return the previous line that represents the end of the current block.
                    index = i - 1;
                    return true;
                }

            index = -1;
            return false;
        }

        /// <summary>
        /// Search for a block separator such as an HTML HEADER.
        /// The index is the end of the previous block.
        /// </summary>
        private static bool CanFindPriorLineOfSection(string[] lines, int cursor, out int index)
        {
            int min = cursor - 20 > 0 ? cursor - 20 : 0;

            for (int i = cursor; i > min; i--)
                foreach (var header in _headers)
                    if (Regex.Match(lines[i], header).Success)
                    {
                        // Return the previous line that represents the end of the previous block.
                        index = i - 1;
                        return true;
                    }

            index = -1;
            return false;
        }

        /// <summary>
        /// Search for a block separator such as an HTML HEADER.
        /// The index is the end of the previous block.
        /// </summary>
        private static bool CanFindNextLineOfSection(string[] lines, int cursor, out int index)
        {
            int max = cursor + 10 > lines.Length - 1 ? lines.Length - 1 : cursor + 10;

            for (int i = cursor; i < max; i++)
                foreach (var header in _headers)
                    if (Regex.Match(lines[i], header).Success)
                    {
                        // Return the previous line that represents the end of the current block.
                        index = i - 1;
                        return true;
                    }

            index = -1;
            return false;
        }

        /// <summary>
        /// Calculate the number of blocks needed to not exceed [maxLen] characters.
        /// </summary>
        private static int CountBlocks(string text, int maxLen)
        {
            int blocks = ((int)text.Length / maxLen);

            if (blocks * maxLen < text.Length)
                blocks++;

            // We add a 30% more blocks or just two more ones because sometimes there is a block
            // with an excessively long length. That is due to unpredictable split sizes
            // based on specific paragraph endings.
            blocks = Math.Max(blocks + (int)Math.Truncate(blocks * 1.30), blocks + 2);

            return blocks;
        }
    }
}
