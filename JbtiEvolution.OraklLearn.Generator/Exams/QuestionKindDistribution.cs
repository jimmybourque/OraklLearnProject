using JbtiEvolution.OraklLearn.Types;
using System.Diagnostics;

namespace JbtiEvolution.OraklLearn.Generator
{
    internal class QuestionKindDistribution
    {
        public List<QuestionKindCount> Kinds { get; set; } = [];
        public int RandomCount { get; set; }
        public int ChapQuestionsCount { get; set; }
        public int ChapQuestionsCountDeviation { get; set; }

        public int GetWorkingKind(string key)
        {
            return Kinds.Where(k => k.Key.Equals(key)).First().Count.GetValueOrDefault();
        }

        public QuestionKindDistribution Clone() => JsonTool.Clone(this);
    }

    [DebuggerDisplay("Key={Key}, Count={Count.GetValueOrDefault()}")]
    internal class QuestionKindCount(string key, bool isEnabled)
    {
        public string Key { get; set; } = key;
        public bool IsEnabled { get; set; } = isEnabled;
        public int? Count { get; set; }
    }
}
