namespace JbtiEvolution.OraklLearn.Types.Rendering;

/// <summary>
/// Controls optional content included when a book is rendered.
/// </summary>
public sealed class BookRenderOptions
{
    /// <summary>
    /// Gets or sets whether audio files and their EPUB playback controls are included.
    /// Defaults to <see langword="true"/> to preserve the existing behavior.
    /// </summary>
    public bool IncludeAudio { get; set; } = true;
}
