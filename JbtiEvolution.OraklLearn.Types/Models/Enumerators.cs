namespace JbtiEvolution.OraklLearn.Types.Models
{
    [Flags]
    public enum ContentTypeProcessing
    {
        None = 0,
        All = Text + MainBookImage + ChapterHeaderImage + AudioBook,
        AudioVisual = MainBookImage + ChapterHeaderImage + AudioBook,
        Text = 1, // Includes titles, sections, chapters, etc.
        MainBookImage = 2,
        ChapterHeaderImage = 4,
        AudioBook = 8
    }

    public enum CountdownOptions
    {
        None = 0,
        Mandatory = 1,
        Optional = 2
    }

    public enum ContentKinds
    {
        Book = 0,
        Exam = 1
    }

    public enum SectionKinds
    {
        Introduction = 0,
        Content = 1,
        Conclusion = 2
    }

    public enum Skills
    {
        Unknown = 0,
        Beginner = 1,
        Intermediate = 2,
        Advanced = 3
    }

    public enum Perspectives
    {
        Unknown = 0,
        Neutral = 1,
        Positive = 2,
        Negative = 3
    }

    public enum States
    {
        Pending = 0,
        Running = 1,
        Error = 2,
        Completed = 3
    }

    public enum BookStyles
    {
        Fact = 0, // Temp: 0.0 - 0.3
        //Fiction = 1, // Temp: 0.7 - 1.2
        //History = 2, // Temp: 0.3 - 0.5
        //Speculative = 3, // Temp: 1.0 - 1.5
        //Fantasy = 4 // Temp: 1
    }
}
