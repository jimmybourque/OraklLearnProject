using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Rendering
{
    public interface IBookRenderable
    {
        public string FileExtension { get; }
        public string ContentType { get; }
        public byte[] RenderOutput(Guid jobId, Book book);
    }
}
