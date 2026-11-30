using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Collections;

namespace JbtiEvolution.OraklLearn.API.Services
{
    internal static class ExamQuestionListComparer
    {
        public static void Compare(List<ContentRevisionDifference> differences,
            string propertyPath, IList currentQuestions, IList revisionQuestions,
            Action<List<ContentRevisionDifference>, string, object?, object?> compareProperties)
        {
            List<ExamQuestion> currentItems = [.. currentQuestions.Cast<ExamQuestion?>().Where(q => q != null)!];
            List<ExamQuestion> revisionItems = [.. revisionQuestions.Cast<ExamQuestion?>().Where(q => q != null)!];


            // Document modified or removed questions in the current revision
            for (int currentIndex = 0; currentIndex < currentItems.Count; currentIndex++)
            {
                var currentItem = currentItems[currentIndex];
                var matched = revisionItems.FirstOrDefault(item => item.ETag != null && item.ETag.Equals(currentItem.ETag));

                if (matched is null)
                {
                    differences.Add(new ContentRevisionDifference
                    {
                        Path = $"{propertyPath}[{currentIndex + 1}]",
                        Change = ContentRevisionChangeType.Removed
                    });
                }
                else
                    compareProperties(differences, $"{propertyPath}[{currentIndex + 1}]", currentItem, matched);
            }


            // Document questions that are in the revision but not in the current list
            for (int revisionIndex = 0; revisionIndex < revisionItems.Count; revisionIndex++)
            {
                var revisionItem = revisionItems[revisionIndex];
                var matched = currentItems.FirstOrDefault(item => item.ETag != null && item.ETag.Equals(revisionItem.ETag));

                if (matched is null)
                    differences.Add(new ContentRevisionDifference
                    {
                        Path = $"{propertyPath}[{revisionIndex + 1}]",
                        Change = ContentRevisionChangeType.Added
                    });
            }
        }
    }
}