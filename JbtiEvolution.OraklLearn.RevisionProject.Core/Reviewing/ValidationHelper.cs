using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Reviewing
{
    internal static class ValidationHelper
    {
        private const int PROJECT_NAME_MIN = 5;
        private const int PROJECT_NAME_MAX = 50;
        private const int PROJECT_EXAM_COUNT_MIN = 1;
        private const int EFFORT_LEVEL_MIN = 1;

        internal static bool IsValidEffortLevel(int level, int count, out ValidationMessage? error)
        {
            int EFFORT_LEVEL_MAX = EFFORT_LEVEL_MIN + count - 1;

            if (level < EFFORT_LEVEL_MIN || level > EFFORT_LEVEL_MAX)
            {
                error = new ValidationMessage(RevisionProjectCodes.EffortLevelViolation,
                    string.Format(RevisionProjectMessages.EffortLevelViolation, EFFORT_LEVEL_MIN, EFFORT_LEVEL_MAX));
                return false;
            }

            error = null;
            return true;
        }

        internal static bool IsValidProjectName(string name, out ValidationMessage? error)
        {
            if (name == null || name.Length < PROJECT_NAME_MIN || name.Length > PROJECT_NAME_MAX)
            {
                error = new ValidationMessage(RevisionProjectCodes.ProjectNameLengthViolation,
                    string.Format(RevisionProjectMessages.ProjectNameLengthViolation, PROJECT_NAME_MIN, PROJECT_NAME_MAX));
                return false;
            }

            error = null;
            return true;
        }

        internal static bool IsValidEidList(List<Guid> eids, int max, out ValidationMessage? error)
        {
            if (eids == null || eids.Count == 0 || eids.Count > max)
            {
                error = new ValidationMessage(RevisionProjectCodes.ProjectExamCountViolation,
                    string.Format(RevisionProjectMessages.ProjectExamCountViolation, PROJECT_EXAM_COUNT_MIN, max));
                return false;
            }

            error = null;
            return true;
        }
    }
}
