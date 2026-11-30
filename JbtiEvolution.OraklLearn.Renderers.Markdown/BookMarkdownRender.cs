using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Rendering;
using System.Globalization;
using System.Text;

namespace JbtiEvolution.OraklLearn.Renderers.Markdown
{
    public class BookMarkdownRender() : IBookRenderable
    {
        public string FileExtension { get { return ObjectExtensions.ReleasedMarkdown; } }
        public string ContentType { get { return "application/json"; } }

        public byte[] RenderOutput(Guid jobId, Book book)
        {
            ArgumentNullException.ThrowIfNull(book);

            Thread.CurrentThread.CurrentUICulture = new CultureInfo(book.Language);

            EnsureBookIndexes(book);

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
    }
}
