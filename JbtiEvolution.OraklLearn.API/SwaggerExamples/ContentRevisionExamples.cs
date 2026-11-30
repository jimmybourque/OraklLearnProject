using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    internal static class ContentRevisionExampleData
    {
        internal static readonly Guid BookId = Guid.NewGuid();
        internal static readonly Guid ExamId = Guid.NewGuid();
        internal static readonly DateTimeOffset CreatedUtc = DateTime.Now.AddDays(-37);

        internal static ContentRevisionSummary Summary(int version = 2) => new()
        {
            Version = version,
            CreatedUtc = CreatedUtc,
            UserId = "author@domain.com",
            Title = "Guide to build a plane",
            Reason = ContentRevisionReason.Save,
            WasPublished = true
        };
    }

    public sealed class ContentRevisionListResponseExample : IExamplesProvider<ContentRevisionListResponse>
    {
        public ContentRevisionListResponse GetExamples() => new()
        {
            CurrentVersion = 3,
            Items =
            [
                ContentRevisionExampleData.Summary(2),
                new ContentRevisionSummary
                {
                    Version = 1,
                    CreatedUtc = ContentRevisionExampleData.CreatedUtc.AddDays(-1),
                    UserId = "author@domain.com",
                    Title = "Guide to build a plane",
                    Reason = ContentRevisionReason.BeforeRestore,
                    RestoredFromVersion = 1,
                    WasPublished = false
                }
            ]
        };
    }

    public sealed class BookContentRevisionEnvelopeExample : IExamplesProvider<ContentRevisionEnvelope<Book>>
    {
        public ContentRevisionEnvelope<Book> GetExamples() => new()
        {
            Metadata = ContentRevisionExampleData.Summary(),
            Content = new Book
            {
                Bid = ContentRevisionExampleData.BookId,
                Language = "en",
                Created = ContentRevisionExampleData.CreatedUtc.UtcDateTime,
                Title = "Guide to build a plane",
                Summary = "A practical introduction to aircraft construction.",
                Tags = ["aviation", "construction"],
                Version = 2
            }
        };
    }

    public sealed class ExamContentRevisionEnvelopeExample : IExamplesProvider<ContentRevisionEnvelope<Exam>>
    {
        public ContentRevisionEnvelope<Exam> GetExamples() => new()
        {
            Metadata = ContentRevisionExampleData.Summary(),
            Content = new Exam
            {
                Eid = ContentRevisionExampleData.ExamId,
                Bid = ContentRevisionExampleData.BookId,
                Date = ContentRevisionExampleData.CreatedUtc.UtcDateTime,
                Title = "Aircraft construction assessment",
                Language = "en",
                Version = 2
            }
        };
    }

    public sealed class ContentRevisionComparisonExample : IExamplesProvider<ContentRevisionComparison>
    {
        public ContentRevisionComparison GetExamples() => new()
        {
            FromVersion = 1,
            ToVersion = 2,
            Differences =
            [
                new ContentRevisionDifference { Path = "$.title", Change = ContentRevisionChangeType.Modified },
                new ContentRevisionDifference { Path = "$.sections[0].chapters[1]", Change = ContentRevisionChangeType.Added }
            ]
        };
    }

    public sealed class RestoreContentRevisionRequestExample : IExamplesProvider<RestoreContentRevisionRequest>
    {
        public RestoreContentRevisionRequest GetExamples() => new() { ExpectedVersion = 3 };
    }

    public sealed class RestoreContentRevisionResponseExample : IExamplesProvider<RestoreContentRevisionResponse>
    {
        public RestoreContentRevisionResponse GetExamples() => new()
        {
            Version = 4,
            RestoredFromVersion = 1
        };
    }

    public sealed class ContentRevisionConflictResponseExample : IExamplesProvider<ContentRevisionConflictResponse>
    {
        public ContentRevisionConflictResponse GetExamples() => new() { CurrentVersion = 4 };
    }
}
