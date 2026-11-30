using JbtiEvolution.OraklLearn.RevisionProject.Core.Models;
using JbtiEvolution.OraklLearn.Types;

namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Mentions
{
    public class MentionGenerator
    {
        private static readonly List<Mention> _dictionaryFr;
        private static readonly List<Mention> _dictionaryEn;

        private readonly List<Mention> _dictionary;
        private readonly Random _random = new();

        static MentionGenerator()
        {
            string bckName = Thread.CurrentThread.CurrentUICulture.Name;

            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("fr");
            _dictionaryFr = JsonTool.To<List<Mention>>(Mentions.Dictionary)!;
            _dictionaryFr.Sort((a, b) => a.Score.CompareTo(b.Score));

            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en");
            _dictionaryEn = JsonTool.To<List<Mention>>(Mentions.Dictionary)!;
            _dictionaryEn.Sort((a, b) => a.Score.CompareTo(b.Score));
        }

        public MentionGenerator()

        {
            if (Thread.CurrentThread.CurrentUICulture.Name == "fr")
                _dictionary = _dictionaryFr;
            else
                _dictionary = _dictionaryEn; // Default is english
        }


        /// <param name="score">
        /// A corresponding message will be provided based on the sentiment rating, which ranges 
        /// from poor to high.
        /// </param>
        /// <param name="exclusions">
        /// The list of individuals and enterprises to exclude. The objective is to exclude any 
        /// individuals or enterprises that have already been presented to the user in the past.
        /// </param>
        public Mention GetMention(int score, List<string> exclusions, List<int> ids)
        {
            // Find the closest score match where entries do not contain excluded persons or enterprises
            var list = _dictionary

                // Score 100: a perfect run! This message can only be used when a score of 100 is reached.
                .Where(m => (score < 100 && m.Score < 100) || (score == 100 && m.Score == 100))

                // Keep the most 20 messages
                .OrderBy(m => Math.Abs(m.Score - score)) // Order by the closest score first              
                .Take(20)
                .ToList();

            ShuffleList(list);

            var found = list.FirstOrDefault(m => !ContainsExclusions(m, exclusions, ids)); // Return the first one that doesn't contain exclusions

            if (found != null)
                return found;

            // If all mentions have been used, reuse any one.
            ShuffleList(list);
            return list[0];
        }


        /// <summary>
        /// Helper method to check if the mention contains excluded persons or enterprises
        /// </summary>
        private static bool ContainsExclusions(Mention mention, List<string> exclusions, List<int> ids)
        {
            HashSet<string> exclusionSet = new HashSet<string>(exclusions, StringComparer.OrdinalIgnoreCase);

            if (ids.Any(id => id == mention.ID))
                return true;

            if (mention.Persons != null && mention.Persons.Any(p => exclusionSet.Contains(p)))
                return true;

            if (mention.Enterprises != null && mention.Enterprises.Any(e => exclusionSet.Contains(e)))
                return true;

            return false;
        }


        /// <summary>
        /// Shuffle the list using the Fisher-Yates shuffle algorithm
        /// </summary>
        private void ShuffleList(List<Mention> list)
        {
            for (int r = 0; r < 10; r++)
            {
                int n = list.Count;
                while (n > 1)
                {
                    n--;
                    int k = _random.Next(n + 1);
                    var value = list[k];
                    list[k] = list[n];
                    list[n] = value;
                }
            }
        }


        /// <summary>
        /// Detect if a value is missing for the range [0:100].
        /// </summary>
        private void ValidateScores()
        {
            var missingScores = new List<int>();
            var scoreSet = new HashSet<int>(_dictionary.Select(x => x.Score));

            for (int i = 0; i <= 100; i++)
                if (!scoreSet.Contains(i))
                    missingScores.Add(i);

            if (missingScores.Count > 0)
                throw new Exception($"{typeof(MentionGenerator).FullName}: missing scores: {string.Join(", ", missingScores)}");
        }
    }
}
