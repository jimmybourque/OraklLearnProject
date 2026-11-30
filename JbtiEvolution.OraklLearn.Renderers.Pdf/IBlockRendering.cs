using Markdig.Syntax;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf
{
    internal interface IBlockRendering
    {
        void DrawBlock(Block block);
    }
}
