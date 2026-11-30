namespace JbtiEvolution.OraklLearn.Types.Models
{
    /// <summary>
    /// Operation requested by an order event.
    /// </summary>
    public enum IndexationAction
    {
        Unknown = 0,

        /// <summary>
        /// Add or replace a content-reference in the target index.
        /// </summary>
        Index = 1,

        /// <summary>
        /// Remove a content-reference from the target index.
        /// </summary>
        Unindex = 2
    }

    public enum IndexingContentKind
    {
        Unknown = 0,

        /// <summary>
        /// The event targets a generated book.
        /// </summary>
        Book = 1,

        /// <summary>
        /// The event targets a generated exam.
        /// </summary>
        Exam = 2
    }
}