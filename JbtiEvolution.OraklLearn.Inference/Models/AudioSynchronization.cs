namespace JbtiEvolution.OraklLearn.Inference.Models
{
    /// <summary>
    /// Time-coded words extracted from an audio file for reader synchronization.
    /// </summary>
    public class AudioSynchronization
    {
        public List<AudioSynchronizationWord> Words { get; set; } = [];
    }

    public class AudioSynchronizationWord
    {
        public required string Text { get; set; }
        public double Start { get; set; }
        public double End { get; set; }
    }
}
