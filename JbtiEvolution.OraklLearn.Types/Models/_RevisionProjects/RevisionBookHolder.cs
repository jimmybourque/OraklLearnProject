using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class RevisionBookHolder
    {
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("sections")]
        public List<RevisionSectionHolder> Sections { get; set; }

        public RevisionBookHolder() { }

        public RevisionBookHolder(Book book)
        {
            Bid = book.Bid;
            Title = book.Title!;
            Sections = [.. book.Sections.Select(s => new RevisionSectionHolder(s))];
        }
    }

    public class RevisionSectionHolder
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("chapters")]
        public List<RevisionChapterHolder> Chapters { get; set; }


        public RevisionSectionHolder() { }

        public RevisionSectionHolder(Section section)
        {
            Index = section.Index;
            Title = section.Title!;
            Chapters = [.. section.Chapters.Select(c => new RevisionChapterHolder
            {
                Index = c.Index,
                Title = c.Title!
            })];
        }
    }

    public class RevisionChapterHolder
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }
    }
}