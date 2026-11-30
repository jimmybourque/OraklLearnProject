using JbtiEvolution.OraklLearn.RevisionProject.Core.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Diagnostics;

namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Reviewing
{
    internal static class ReviewingHelper
    {
        private class ChapterIncorrectRate
        {
            public Guid Bid { get; set; }
            public int ChapterIndex { get; set; }
            public int IncorrectCount { get; set; }
        }


        /// <summary>
        /// Generates a high-level recommendation on sections/chapters that need review or are mastered.
        /// </summary>
        internal static (List<ChapterReviewBookItem>, List<ChapterMasteryItem>)
            GenerateRecommendations(RevisionProjectItem project)
        {
            // Key: (BookId, SectionIndex, ChapterIndex)
            var tracker = new Dictionary<(Guid BookId, int ChapterIndex), SectionChapterTracker>();

            SetEvaluationQuestionStatus(project, tracker);

            List<BookFragment> difficult = BuildFailedChapterList(tracker);
            List<ChapterIncorrectRate> incorrectRates = GetChapterIncorrectRate(project);
            List<ChapterReviewBookItem> reviewChapters = SortTopChapters(project.Books, difficult);

            SetBooksIncorrectRate(project, incorrectRates, reviewChapters);

            // Sort by highest rating at the top
            reviewChapters = [.. reviewChapters.OrderByDescending(c => c.IncorrectRate)];

            List<ChapterMasteryItem> masteryChapters = BuildMasteredChaptersList(project.Books, tracker);

            return (reviewChapters, masteryChapters);
        }


        /// <summary>
        /// Calculates the sum of incorrect questions for the chapters in the list.
        /// </summary>
        private static void SetBooksIncorrectRate(RevisionProjectItem project, List<ChapterIncorrectRate> incorrectRates, List<ChapterReviewBookItem> reviewChapters)
        {
            int answeredCount = project.QuestionsKpi.Where(kpi => kpi.History?.Count > 0).Count();

            foreach (ChapterReviewBookItem book in reviewChapters)
            {
                int failed = book.Chapters.Sum(chp =>
                    incorrectRates.FirstOrDefault(
                        rate => rate.Bid.Equals(book.Bid) && rate.ChapterIndex.Equals(chp.Index))?.IncorrectCount ?? 0);

                book.IncorrectRate = Math.Round(failed * 100M / answeredCount, 1);
            }
        }


        /// <summary>
        /// Build the most difficult chapters that the user needs to review.  
        /// </summary>
        private static List<BookFragment> BuildFailedChapterList(
            Dictionary<(Guid BookId, int ChapterIndex), SectionChapterTracker> tracker)
        {
            var fragments = new List<BookFragment>();

            foreach (var entry in tracker.Values)
                // If any question in a section/chapter needs review, we classify the entire section/chapter as "Needs Review".
                if (entry.NeedsReviewCount > 0)
                    fragments.Add(new BookFragment
                    {
                        Bid = entry.Bid,
                        SectionIndex = entry.SectionIndex,
                        ChapterIndex = entry.ChapterIndex
                    });

            return fragments;
        }


        /// <summary>
        /// Build the chapters list based on the user's mastery.  
        /// </summary>
        private static List<ChapterMasteryItem> BuildMasteredChaptersList(List<RevisionBookHolder> books,
            Dictionary<(Guid BookId, int ChapterIndex), SectionChapterTracker> tracker)
        {
            var recommendations = new List<ChapterMasteryItem>();

            foreach (var entry in tracker.Values)
            {
                if (entry.QuestionCount == 0)
                {
                    Debug.Assert(false, "Division by zero");
                    continue; // Just a safety
                }

                double masteredRatio = (double)entry.MasteredCount / entry.QuestionCount;

                if (masteredRatio >= 0.9)  // Check if mastered ≥ 90%
                    recommendations.Add(new ChapterMasteryItem
                    {
                        Bid = entry.Bid,
                        BookTitle = books.FirstOrDefault(book => book.Bid == entry.Bid)?.Title,
                        SectionIndex = entry.SectionIndex,
                        ChapterIndex = entry.ChapterIndex
                    });
            }

            return recommendations;
        }


        /// <summary>
        /// Calculates the failure rate by chapter for all answered questions.
        /// </summary>
        private static List<ChapterIncorrectRate> GetChapterIncorrectRate(RevisionProjectItem project)
        {
            List<ChapterIncorrectRate> rates = [];

            foreach (var questionKpi in project.QuestionsKpi)
            {
                if (questionKpi.History.LastOrDefault()?.IsIncorrect == true)
                {
                    Guid bid = project.Exams[questionKpi.ExamIndex].Bid;
                    int questionIndex = project.Exams[questionKpi.ExamIndex].Questions[questionKpi.QuestionIndex].ChapterIndex;
                    ChapterIncorrectRate? stat = rates.FirstOrDefault(r => r.Bid.Equals(bid) && r.ChapterIndex.Equals(questionKpi.QuestionIndex));

                    stat ??= new();
                    stat.IncorrectCount++;
                    stat.Bid = bid;
                    stat.ChapterIndex = questionIndex;
                    rates.Add(stat);
                }
            }

            return rates;
        }


        /// <summary>
        /// We iterate over each KPI entry to find the corresponding exam and question and evaluate the knowledge status.
        /// </summary>
        private static void SetEvaluationQuestionStatus(RevisionProjectItem project,
            Dictionary<(Guid BookId, int ChapterIndex), SectionChapterTracker> tracker)
        {
            foreach (var questionKpi in project.QuestionsKpi)
            {
                // We skip questions with fewer than 2 recorded attempts:
                if (questionKpi.History.Count < 2)
                    continue;

                // Safety check in case ExamIndex is out of bounds:
                if (questionKpi.ExamIndex < 0 || questionKpi.ExamIndex >= project.Exams.Count)
                    continue;

                var exam = project.Exams[questionKpi.ExamIndex];
                // Safety check in case QuestionIndex is out of bounds:
                if (questionKpi.QuestionIndex < 0 || questionKpi.QuestionIndex >= exam.Questions.Count)
                    continue;

                var question = exam.Questions[questionKpi.QuestionIndex];

                // Identify the Book, Section, and Chapter:
                var key = (exam.Bid, question.ChapterIndex);
                if (!tracker.TryGetValue(key, out SectionChapterTracker? value))
                {
                    value = new SectionChapterTracker
                    {
                        Bid = exam.Bid,
                        SectionIndex = question.SectionIndex,
                        ChapterIndex = question.ChapterIndex
                    };
                    tracker[key] = value;
                }

                // Evaluate this single question's status:
                var status = EvaluateQuestionStatus(questionKpi.History);
                value.QuestionCount++;

                if (status == QuestionStatus.NeedsReviewDueToDifficulty || status == QuestionStatus.NeedsReviewDueToRegression)
                    value.NeedsReviewCount++;
                else if (status == QuestionStatus.Mastered)
                    tracker[key].MasteredCount++;
            }
        }


        public class ChapterItem
        {
            public Guid Bid { get; set; }
            public string BookTitle { get; set; }
            public int ChapterIndex { get; set; }
            public string? ChapterTitle { get; set; }
            public int Count { get; set; }
        }


        /// <summary>
        /// Sort the most difficult chapters that have the most recommendations.
        /// </summary>
        private static List<ChapterReviewBookItem> SortTopChapters(List<RevisionBookHolder> books, List<BookFragment> mostDifficults)
        {
            List<ChapterItem> reviewItems = mostDifficults
                .GroupBy(x => new { x.Bid, x.ChapterIndex })
                .Select(group => new ChapterItem()
                {
                    Bid = group.Key.Bid,
                    BookTitle = books.FirstOrDefault(book => book.Bid == group.Key.Bid)?.Title!,
                    ChapterIndex = group.Key.ChapterIndex,

                    // Try to get the chapter name
                    ChapterTitle = books
                        .FirstOrDefault(book => book.Bid == group.Key.Bid)?
                        .Sections
                        .SelectMany(section => section.Chapters)
                        .FirstOrDefault(chapter => chapter.Index == group.Key.ChapterIndex)
                        ?.Title,

                    Count = group.Count()
                })

                // Exclude the group if the chapter name cannot be found
                .Where(g => !string.IsNullOrEmpty(g.ChapterTitle))
                .OrderByDescending(g => g.Count)

                // Return a maximum number of chapters to review
                .Take(6)
                .ToList();

            List<ChapterReviewBookItem> list = [];

            foreach (var item in reviewItems)
            {
                if (list.Count == 0 || list[^1].Bid != item.Bid)
                {
                    list.Add(new ChapterReviewBookItem()
                    {
                        Bid = item.Bid,
                        Title = item.BookTitle,
                        Chapters = []
                    });
                }

                list[^1].Chapters.Add(new ChapterReviewChapterItem()
                {
                    Index = item.ChapterIndex,
                    Title = item.ChapterTitle,
                    Count = item.Count
                });
            }

            return list;
        }


        /// <summary>
        /// Analyze the question's KPI history and determine the question status and reason. High difficulty means 
        /// the majority of the recent attempts (up to last 4) were partial or fail. Regression means the question 
        /// was answered correctly, but the very last attempt was partial/fail.
        /// </summary>
        private static QuestionStatus EvaluateQuestionStatus(List<RevisionQuestionKpiHistory> history)
        {
            // Sort the attempts in ascending order by Date to get the latest at the end.
            var ordered = history.OrderBy(h => h.Date).ToList();

            // If 4 or more attempts exist, consider only the last 4:
            var recentAttempts = ordered.Count > 4
                ? ordered.Skip(ordered.Count - 4).ToList()
                : ordered;

            // 1) Check "Learning Difficulty":
            //    If the majority of these attempts are Partial(1) or Fail(0), mark as Needs Review due to difficulty.
            var failOrPartialCount = recentAttempts.Count(h => h.ScoreLevel == 0 || h.ScoreLevel == 1);
            if (failOrPartialCount > recentAttempts.Count / 2.0)
                return QuestionStatus.NeedsReviewDueToDifficulty;

            // 2) Check "Regression": compare the last 2 attempts:
            if (recentAttempts.Count >= 2)
            {
                var secondLast = recentAttempts[recentAttempts.Count - 2];
                var last = recentAttempts[recentAttempts.Count - 1];

                bool wasCorrectThenFailedOrPartial =
                    secondLast.ScoreLevel == 2 && (last.ScoreLevel == 0 || last.ScoreLevel == 1);

                if (wasCorrectThenFailedOrPartial)
                    return QuestionStatus.NeedsReviewDueToRegression;
            }

            // 3) Check "Mastery":
            //    - Out of the last 4 attempts, at least 3 are Correct
            //    - No failing attempts in the last 2 tries (ScoreLevel != 0)
            int correctCount = recentAttempts.Count(h => h.ScoreLevel == 2);
            bool lastTwoNoFails = recentAttempts
                .Skip(Math.Max(0, recentAttempts.Count - 2))
                .All(h => h.ScoreLevel != 0);

            if (correctCount >= 3 && lastTwoNoFails)
                return QuestionStatus.Mastered;

            // Otherwise, it's neutral: not requiring immediate "review" nor "mastered".
            return QuestionStatus.None;
        }


        /// <summary>
        /// Provides per-question analysis, including question type, to see which questions are difficult.
        /// </summary>
        internal static List<QuestionAnalysisItem> AnalyzeAllQuestions(RevisionProjectItem project)
        {
            var results = new List<QuestionAnalysisItem>();

            // Iterate over all question KPIs:
            foreach (var questionKpi in project.QuestionsKpi)
            {
                // We'll only analyze questions with at least 2 attempts.
                if (questionKpi.History.Count < 2)
                    continue;

                // Check bounds:
                if (questionKpi.ExamIndex < 0 || questionKpi.ExamIndex >= project.Exams.Count)
                    continue;
                var exam = project.Exams[questionKpi.ExamIndex];

                if (questionKpi.QuestionIndex < 0 || questionKpi.QuestionIndex >= exam.Questions.Count)
                    continue;

                var question = exam.Questions[questionKpi.QuestionIndex];

                // Evaluate:
                var status = EvaluateQuestionStatus(questionKpi.History);

                // Gather details:
                var item = new QuestionAnalysisItem
                {
                    Eid = exam.Eid,
                    Bid = exam.Bid,
                    ExamIndex = questionKpi.ExamIndex,
                    QuestionIndex = questionKpi.QuestionIndex,
                    QuestionKind = question.Kind!,
                    QuestionText = question.QuestionText!,
                    Status = status
                };

                results.Add(item);
            }

            return results;
        }
    }
}
