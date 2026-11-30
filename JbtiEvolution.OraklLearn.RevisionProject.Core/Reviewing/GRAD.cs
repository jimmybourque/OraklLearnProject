using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Diagnostics;

namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Reviewing
{
    /// <summary>
    /// Algorithm GRAD - Gradual Retention through Adaptive Distribution
    /// </summary>
    internal static class GRAD
    {
        private static readonly Random _random = new(Math.Max(DateTime.Now.Millisecond, 1) * Math.Max(DateTime.Now.Nanosecond, 1));

        public static bool IsCompleted(RevisionSession session)
        {
            Debug.WriteLine(">>>> IsCompleted::" + session?.UnifiedQuestionSet!.Count(u => u.Answered).ToString());
            return session?.UnifiedQuestionSet!.All(u => u.Answered) == true;
        }


        /// <summary>
        /// Calculate the rate of correct answers during the last three review sessions.
        /// </summary>
        public static int CaculRate(RevisionProjectItem project)
        {
            RevisionSession[] sessions = project.Sessions.TakeLast(3).ToArray();

            int[] measures = sessions
                .SelectMany(ses => ses.UnifiedQuestionSet)
                .Select(kpi => kpi.ScoreLevel)
                .ToArray();

            int success = measures
                .Where(m => m == RevisionQuestionKpiHistory.SCORE_LEVEL_CORRECT)
                .Count();

            // Ratio in %
            return success * 100 / measures.Length;
        }


        /// <summary>
        /// Shuffle the question list in the session
        /// </summary>
        public static void ShuffleList<T>(List<T> keys)
        {
            for (int loop = 0; loop < 100; loop++)
            {
                int n = keys.Count;
                for (int i = 0; i < n; i++)
                {
                    int j = _random.Next(i, n); // Random index between i and n-1
                    var temp = keys[i];
                    keys[i] = keys[j];
                    keys[j] = temp;
                }
            }
        }


        /// <summary>
        /// Builds a set of questions based on the KPI metrics of the questions.
        /// </summary>
        public static void BuildQuestionSet(RevisionProjectItem project, RevisionSession session, int size)
        {
            List<RevisionQuestionKpi> kpis = JsonTool.Clone(project.QuestionsKpi)!;
            ShuffleList(kpis);

            var sorted = kpis
                .OrderBy(q => q.History.Count > 0 ? q.History.Last().Bucket : 0)
                .Take(size)
                .ToList();

            session.QuestionsBlock = new()
            {
                QuestionCount = sorted.Count,
                ProgressValue = 0,
            };

            session.UnifiedQuestionSet = [];

            // Create the reference for all retained questions for the session.  
            for (int i = 0; i < sorted.Count; i++)
            {
                var question = project.Exams[sorted[i].ExamIndex].Questions[sorted[i].QuestionIndex];

                session.QuestionsBlock.Questions.Add(question);
                session.UnifiedQuestionSet.Add(new()
                {
                    ExamIndex = sorted[i].ExamIndex,
                    QuestionIndex = sorted[i].QuestionIndex
                });
            }

            // Mix again to enhance the question blend
            ShuffleList(session.UnifiedQuestionSet);
            for (int index = 0; index < session.UnifiedQuestionSet.Count; index++)
                session.UnifiedQuestionSet[index].PresentedIndex = index + 1;


            for (int i = 0; i < session.UnifiedQuestionSet.Count; i++)
            {
                var question = project.Exams[sorted[i].ExamIndex].Questions[sorted[i].QuestionIndex];
                session.UnifiedQuestionSet[i].PresentedIndex = i + 1;
            }
        }


        /// <summary>
        /// This code adjusts the difficulty level of questions based on user performance. 
        /// Correct answers move the question to higher buckets, reducing its frequency, 
        /// with larger jumps for consecutive correct attempts. Partially correct answers 
        /// keep the question in the same bucket unless repeated difficulties occur, while 
        /// incorrect answers lower the bucket to increase repetition, with larger downgrades
        /// for consistent struggles.
        /// </summary>
        public static void ApplyDistribution(
            RevisionQuestionKpi kpi, RevisionQuestionKpiHistory history, int scoreLevel)
        {
            if (scoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_CORRECT)
                ApplyCorrectDistribution(kpi, history);
            else if (scoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_PARTIALY_CORRECT)
                ApplyPartialyCorrectDistribution(kpi, history);
            else if (scoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_INCORRECT ||
                     scoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_SKIPPED)
                ApplyIncorrectDistribution(kpi, history);
        }


        /// <summary>
        /// If the question is answered incorrectly, downgrade to a lower bucket 
        /// to increase its presentation frequency for better learning.
        /// </summary>
        private static void ApplyIncorrectDistribution(
            RevisionQuestionKpi kpi, RevisionQuestionKpiHistory history)
        {
            int vector = 0;

            // Rule1: The current one is incorrect and the last two attempts were partially correct or incorrect:
            //        Move to -2 lower buckets (indicates major difficulty).
            bool rule1 = kpi.History.Count >= 2 &&
                         kpi.History.TakeLast(2).All(measure => measure.IsIncorrect || measure.IsPartialyCorrect);
            if (rule1) vector = -2;


            // Rule2: The current one is incorrect and the last attempt was partially correct or incorrect:
            //        Move to -1 lower bucket (indicates difficulty in learning).
            bool rule2 = kpi.History.Count >= 1 &&
                         kpi.History.TakeLast(1).All(measure => measure.IsIncorrect || measure.IsPartialyCorrect);
            if (rule2) vector = -1;


            // Rule3: The current one is incorrect and the last sequence is a correct one, followed by two incorrect ones:
            //        Move to -1 lower bucket (major regression).
            bool rule3 = kpi.History.Count >= 3;
            if (rule3)
            {
                var kpis = kpi.History.TakeLast(3).ToArray();
                rule3 = kpis[0].IsCorrect && kpis[1].IsIncorrect && kpis[2].IsIncorrect;
            }

            if (rule3) vector = -1;


            // Rule4: The current one is incorrect and the last attempt was correct:
            //        Keep in the same bucket (minor regression).
            bool rule4 = kpi.History.Count >= 1 &&
                         kpi.History.TakeLast(1).All(measure => measure.IsCorrect);
            if (rule4) vector = 0;


            // Rule5: The current one is incorrect:
            //        Move to -1 lower bucket
            if (!rule1 && !rule2 && !rule3 && !rule4) vector = -1;


            if (kpi.History.Any())
                history.Bucket = kpi.History.Last().Bucket + vector;
            else
                history.Bucket = vector;
        }


        /// <summary>
        /// If the question is partially correct, the user demonstrates partial understanding. 
        /// The question remains at the same frequency, but persistent difficulty leads to a downgrade.
        /// </summary>
        private static void ApplyPartialyCorrectDistribution(
            RevisionQuestionKpi kpi, RevisionQuestionKpiHistory history)
        {
            int vector = 0;


            // Rule1: The current one is partialy correct and the last attempt was correct:
            //        Move to -1 lower bucket (indicates difficulty in learning).
            bool rule1 = kpi.History.Count >= 1 &&
                         kpi.History.TakeLast(1).All(measure => measure.IsCorrect);
            if (rule1) vector = -1;


            // Rule2: The current one is partialy correct and the last attempt was incorrect:
            //        Keep in the same bucket (indicates progression).
            bool rule2 = kpi.History.Count >= 1 &&
                         kpi.History.TakeLast(1).All(measure => measure.IsIncorrect);
            if (rule2) vector = 0;


            // Rule3: No prior failed attempts:
            //        Keep in the same bucket.
            if (!rule1 && !rule2) vector = 0;


            if (kpi.History.Any())
                history.Bucket = kpi.History.Last().Bucket + vector;
            else
                history.Bucket = vector;
        }


        /// <summary>
        /// If the question is successfully answered, upgrade to a higher-level bucket 
        /// to reduce its presentation frequency to the user.
        /// </summary>
        private static void ApplyCorrectDistribution(
            RevisionQuestionKpi kpi, RevisionQuestionKpiHistory history)
        {
            int vector = 0;


            // Rule1: The current one is correct and the last two attempts were correct:
            //        Move to +3 higher buckets (demonstrates mastery).
            bool rule1 = kpi.History.Count >= 2 &&
                         kpi.History.TakeLast(2).All(measure => measure.IsCorrect);
            if (rule1) vector = 3;


            // Rule2: The current one is correct and the last attempt was correct:
            //        Move to +2 higher buckets (indicates good understanding).
            bool rule2 = kpi.History.Count >= 1 &&
                         kpi.History.TakeLast(1).All(measure => measure.IsCorrect);
            if (rule2) vector = 2;


            // Rule3: The current one is correct:
            //        Move to +1 higher bucket.
            if (!rule1 && !rule2) vector = 1;


            if (kpi.History.Any())
                history.Bucket = kpi.History.Last().Bucket + vector;
            else
                history.Bucket = vector;
        }


        /// <summary>
        /// The website requests a new block of questions. When an answer to a question is provided, 
        /// the session list is updated. The next question blocks will not contain answered questions.
        /// </summary>
        /// <param name="answered">
        /// Either no answered object is provided, or the client-side provided 
        /// the list of buffered questions with no answers yet, or the client-side provides the 
        /// answered question.
        /// </param>
        public static RevisionProjectQuestionsBlock NextBlock(List<int> noAnsweredIndex,
            RevisionSession session, RevisionProjectItem project, int maxSize)
        {
            if (session?.UnifiedQuestionSet == null)
                throw new Exception("Internal error: missing UnifiedQuestionSet from the session");

            int answeredCount = session.UnifiedQuestionSet!.Count(u => u.Answered);


            // Build the new unanswered question block
            var nextBlock = session.UnifiedQuestionSet!

                // Exclude questions already previously answered
                .Where(q => !q.Answered)

                // Unanswered ones (buffered on the client-side) are just temporarily excluded from the next block.
                .Where(q => !noAnsweredIndex!.Any(i => i == q.PresentedIndex))

                // Returns the next number of questions up to {max}
                .Take(maxSize)
                .ToArray();


            // Build the block of questions
            return new()
            {
                QuestionCount = session.UnifiedQuestionSet!.Count,
                ProgressValue = answeredCount + noAnsweredIndex.Count,
                Questions = nextBlock.Select(n =>
                {
                    var question = project.Exams[n.ExamIndex].Questions[n.QuestionIndex];
                    question.Index = n.PresentedIndex;
                    return question;
                }).ToList()
            };
        }
    }
}
