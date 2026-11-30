using JbtiEvolution.OraklLearn.Types.Models._Books;
using System.Reflection;
using System.Resources;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public enum ContentWriterScope
    {
        None = 0,
        Summary = 1,
        Introduction = 2,
        Chapter = 3,
        Conclusion = 4
    }

    public enum TextExpansionLevel
    {
        Short = 0,
        Moderate = 1,
        Long = 2
    }

    public enum TextLayout
    {
        Paragraphs = 0,
        Complex = 1
    }

    public enum WritingType
    {
        None,
        Formal,
        Informal,
        Professional,
        Persuasive,
        Technical,
        Academic,
        Marketing,
        Narrative,
        Journalistic,
        Conversational,
        Explanatory,
        Analytical,
        Popularization,
        Argumentative,
        Tutorial,
        Descriptive,
        Motivational,
        Inspirational,
        Factual,
        Educational
    }

    public enum CultureType
    {
        None,
        Western,
        EasternAsian,
        SouthAsian,
        African,
        ArabIslamic,
        LatinAmerican,
        NativeAmerican,
        Inuit,
        Polynesian
    }

    public static class BookEnumExtensions
    {
        private static ResourceManager _resource = new(typeof(EnumValues).FullName!, Assembly.GetExecutingAssembly()!);

        public static string LocalizedName(this Enum value)
        {

            string? name = _resource.GetString($"{value.GetType().Name}_{value}");

            if (string.IsNullOrWhiteSpace(name))
                return value.ToString(); // fallback
            else
                return name;
        }
    }
}
