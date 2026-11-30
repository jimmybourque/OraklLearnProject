using JbtiEvolution.OraklLearn.Types.Configuring;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class BookSettings
    {
        public static readonly string[] VOICES = ["male", "female", "random"];

        public const int MIN_SUBJECT_LENGTH = 20;
        public const int MAX_SUBJECT_LENGTH = 130;
        public const int MIN_KEYWORDS_LENGTH = 10;
        public const int MAX_KEYWORDS_LENGTH = 170;
        private const int VERBOSITY_MIN = 1;
        private const int VERBOSITY_MAX = 3;
        private const string VERBOSITY_RANGE = "[1:3]";

        [SwaggerSchema("The language used to generate the exam content. Accepted values are 'en' and 'fr'")]
        [JsonPropertyName("language")]
        [Length(2, 2)]
        public string Language { get; set; }

        [SwaggerSchema("Specify whether a book cover image is generated.")]
        [JsonPropertyName("bookImageEnabled")]
        public bool BookImageEnabled { get; set; }

        [SwaggerSchema("Specify whether an image is generated for each chapter.")]
        [JsonPropertyName("chapterImageEnabled")]
        public bool ChapterImageEnabled { get; set; }

        [SwaggerSchema("Specify whether audio files are generated.")]
        [JsonPropertyName("audioEnabled")]
        public bool AudioEnabled { get; set; }

        [SwaggerSchema("Specify whether a quiz is generated at the end of each section.")]
        [JsonPropertyName("quizEnabled")]
        public bool QuizEnabled { get; set; }

        [SwaggerSchema("Specify whether sources related to the chapter content are documented.")]
        [JsonPropertyName("sourceEnabled")]
        public bool SourceEnabled { get; set; }

        [SwaggerSchema("A brief sentence provided by the user describing the book.")]
        [JsonPropertyName("subject")]
        [MaxLength(200)]
        public string? Subject { get; set; }

        [SwaggerSchema("Keywords provided by the user to identify relevant information for inclusion in the book.")]
        [JsonPropertyName("keywords")]
        [MaxLength(200)]
        public string? Keywords { get; set; }

        [SwaggerSchema("Voice IDs for the audiobook 'male', 'female' and 'random'.")]
        [JsonPropertyName("voice")]
        [MaxLength(15)]
        public string Voice { get; set; }

        [SwaggerSchema("Determine if the content will be 'neutral', 'positive' or 'negative'.")]
        [JsonPropertyName("perspective")]
        [MaxLength(30)]
        public string Perspective { get; set; }

        [SwaggerSchema("Determine if the content is intended for 'beginner', 'intermediate' or 'advanced' users.")]
        [JsonPropertyName("skill")]
        [MaxLength(30)]
        public string Skill { get; set; }

        [SwaggerSchema("Determine a few additional scopes to improve the context.")]
        [JsonPropertyName("constraints")]
        public RequestBookConstraints? Constraints { get; set; }

        private int _chapterCount = 6;

        [SwaggerSchema("Determine the expected number of chapters in the book.")]
        [JsonPropertyName("chapterCount")]
        public int ChapterCount
        {
            get { return _chapterCount; }
            set
            {
                const int MIN = 5;
                const int MAX = 40;

                if (value < MIN)
                    throw new Exception(string.Format(
                        TypesMessages.PropMinPolicy, nameof(ChapterCount), MIN));

                if (value > MAX)
                    throw new Exception(string.Format(
                        TypesMessages.PropMaxPolicy, nameof(ChapterCount), MAX));

                _chapterCount = value;
            }
        }

        [SwaggerSchema("Only the value 'Fact' is supported at the moment.")]
        [JsonPropertyName("style")]
        public BookStyles Style { get; set; }

        [SwaggerSchema("The verbosity level can be between " + VERBOSITY_RANGE +
            ". 1 = minimal information, 3 = maximum information.")]
        [JsonPropertyName("verbosity")]
        public int Verbosity { get; set; }

        public float GetTemperature() => Style switch
        {
            BookStyles.Fact => 0.3F,
            //BookStyles.Fiction => 1.0,
            //BookStyles.History => 0.3,
            //BookStyles.Speculative => 1.3,
            //BookStyles.Fantasy => 1.0,
            _ => throw new ApplicationException(
                    string.Format(TypesMessages.EnumValueNotSupported, typeof(BookStyles).Name, Style))
        };

        public string GetLanguage() => Language == "fr" ? "français" : "english";

        public Skills GetSkill() => Skill switch
        {
            "beginner" => Skills.Beginner,
            "intermediate" => Skills.Intermediate,
            "advanced" => Skills.Advanced,
            _ => Skills.Unknown
        };

        public Perspectives GetPerspective() => Perspective.ToLower() switch
        {
            "neutral" => Perspectives.Neutral,
            "positive" => Perspectives.Positive,
            "negative" => Perspectives.Negative,
            _ => Perspectives.Unknown
        };

        public float GetTopP() => Style switch
        {
            BookStyles.Fact => 0.7F,
            _ => throw new ApplicationException(
                    string.Format(TypesMessages.EnumValueNotSupported, typeof(BookStyles).Name, Style))
        };

        [SwaggerSchema("The structure of sections and chapters of the book.")]
        [JsonPropertyName("sections")]
        public List<RequestBookStructureSection>? Sections { get; set; } = [];

        [SwaggerSchema("The details about the invoice presented to the user.")]
        [JsonPropertyName("presentedInvoice")]
        public Invoice? PresentedInvoice { get; set; }

        public int GetTextGenerationIterationCount() => Verbosity switch
        {
            VERBOSITY_MIN => 1,
            2 => 2,
            VERBOSITY_MAX => 3,
            _ => throw new Exception(string.Format(TypesMessages.UnsupportedLevelValue, Verbosity)),
        };

        public int GetTopGenerationIterationCount() => 3;

        public static string GetVoiceCode(SystemSettings settings, string voice)
        {
            string code = voice.ToLower();

            if (code == VOICES[0])
                return settings.MaleVoice;

            if (code == VOICES[1])
                return settings.FemaleVoice;

            if (code == VOICES[2])
            {
                int i = new Random(DateTime.Now.Millisecond ^ DateTime.Now.Second)
                    .Next(0, settings.RandomVoices.Length - 1);

                return settings.RandomVoices[i];
            }

            throw new Exception(string.Format(TypesMessages.UnsupportedVoiceValue, voice));
        }

        public virtual ValidationMessage[] Valid()
        {
            List<ValidationMessage> messages = [];

            const int MIN_VERBOSITY_VALUE = 1;
            const int MAX_VERBOSITY_VALUE = 3;

            if (!IsValidSubject(Subject, out int? sbCode, out string? sbMessage))
                messages.Add(new(sbCode!.Value, sbMessage!));

            if (!AreValidKeywords(Keywords, out int? kwCode, out string? kwMessage))
                messages.Add(new(kwCode!.Value, kwMessage!));

            if (!IsValidChapterCount(ChapterCount, out int? ccCode, out string? ccMessage))
                messages.Add(new(ccCode!.Value, ccMessage!));

            if (Verbosity < MIN_VERBOSITY_VALUE || Verbosity > MAX_VERBOSITY_VALUE)
                messages.Add(new(TypesCodes.Model_InvalidVerbosity,
                    string.Format(TypesMessages.Model_InvalidVerbosity, MIN_VERBOSITY_VALUE, MAX_VERBOSITY_VALUE)));

            if (!VOICES.Any(e => e.Equals(Voice?.ToLower()) == true))
                messages.Add(new(TypesCodes.Model_UnsupportedVoiceType, TypesMessages.Model_UnsupportedVoiceType));

            if (GetPerspective() == Perspectives.Unknown)
                messages.Add(new(TypesCodes.Model_UnsupportedPerspective, TypesMessages.Model_UnsupportedPerspective));

            if (GetSkill() == Skills.Unknown)
                messages.Add(new(TypesCodes.Model_UnsupportedSkill, TypesMessages.Model_UnsupportedSkill));

            if (!IsValidLanguage(Language))
                messages.Add(new(TypesCodes.Model_UnsupportedLanguageCode, TypesMessages.Model_UnsupportedLanguageCode));

            Sections?.ToList().ForEach(s => messages.AddRange(s.Valid()));

            return [.. messages];
        }

        public static bool IsValidChapterCount(int chapterCount, out int? code, out string? message)
        {
            const int MIN_CHAPTER_COUNT = 1;
            const int MAX_CHAPTER_COUNT = 40;

            if (chapterCount < MIN_CHAPTER_COUNT || chapterCount > MAX_CHAPTER_COUNT)
            {
                code = TypesCodes.Model_InvalidChapterCountRange;
                message = string.Format(TypesMessages.Model_InvalidChapterCountRange, MIN_CHAPTER_COUNT, MAX_CHAPTER_COUNT);
                return false;
            }

            code = null;
            message = null;
            return true;
        }

        public static bool IsValidSubject(string subject, out int? code, out string? message)
        {
            if (subject == null || subject!.Length < MIN_SUBJECT_LENGTH || subject!.Length > MAX_SUBJECT_LENGTH)
            {
                code = TypesCodes.Model_SubjectLengthViolation;
                message = string.Format(TypesMessages.Model_SubjectLengthViolation, MIN_SUBJECT_LENGTH, MAX_SUBJECT_LENGTH);
                return false;
            }

            code = null;
            message = null;
            return true;
        }

        public static bool AreValidKeywords(string keywords, out int? code, out string? message)
        {
            if (keywords == null || keywords!.Length < MIN_KEYWORDS_LENGTH || keywords!.Length > MAX_KEYWORDS_LENGTH)
            {
                code = TypesCodes.Model_KeywordsLengthViolation;
                message = string.Format(TypesMessages.Model_KeyworkdsLengthViolation, MIN_KEYWORDS_LENGTH, MAX_KEYWORDS_LENGTH);
                return false;
            }

            code = null;
            message = null;
            return true;
        }

        public string GetFormattedSubject()
        {
            return string.Format(TypesMessages.FormatSubjectAndKeywords, Subject, Keywords);
        }

        public static string GetFormattedSubject(string subject, string keywords)
        {
            return string.Format(TypesMessages.FormatSubjectAndKeywords, subject, keywords);
        }

        public static bool IsValidLanguage(string language)
        {
            string[] LANGUAGES = ["fr", "en"];

            return LANGUAGES.Any(e => e.Equals(language?.ToLower()) == true);
        }
    }

    public class RequestBookStructureSection
    {
        [JsonPropertyName("title")]
        [MaxLength(1000)] // Just to prevent large volumes in case of an attack, the rest is reviewed manually.
        public required string Title { get; set; }

        [JsonPropertyName("chapters")]
        public List<RequestBookStructureChapter> Chapters { get; set; } = [];

        public ValidationMessage[] Valid()
        {
            List<ValidationMessage> messages = [];

            const int MIN_TITLE_LENGTH = 5;

            // Update the value of the variable 'inputMaxLength' in 'structure-editor.js'
            const int MAX_TITLE_LENGTH = 120;

            if (Title == null || Title!.Length < MIN_TITLE_LENGTH || Title!.Length > MAX_TITLE_LENGTH)
            {
                messages.Add(new(TypesCodes.Model_SectionTitleLengthViolation,
                    string.Format(TypesMessages.Model_SectionTitleLengthViolation, MIN_TITLE_LENGTH, MAX_TITLE_LENGTH)));
            }

            if (Chapters == null || Chapters!.Count == 0)
            {
                messages.Add(new(TypesCodes.Model_ChaptersMandatoryViolation,
                    TypesMessages.Model_ChaptersMandatoryViolation));
            }

            foreach (var chapter in Chapters!)
                if (chapter == null | chapter!.Title.Length < MIN_TITLE_LENGTH || chapter!.Title.Length > MAX_TITLE_LENGTH)
                {
                    messages.Add(new(TypesCodes.Model_ChapterTitleLengthViolation,
                        string.Format(TypesMessages.Model_ChapterTitleLengthViolation, MIN_TITLE_LENGTH, MAX_TITLE_LENGTH)));
                }

            return [.. messages];
        }
    }

    public class RequestBookStructureChapter
    {
        [JsonPropertyName("title")]
        [MaxLength(1000)] // Just to prevent large volumes in case of an attack, the rest is checked manually.
        public required string Title { get; set; }

        [JsonPropertyName("relatedContents")]
        public List<string> RelatedContents { get; set; } = [];
    }

    public class RequestBookConstraints
    {
        [SwaggerSchema("Specify the location, such as a country, region, state, or city.")]
        [JsonPropertyName("location")]
        [MaxLength(50)] // Just to prevent large volumes in case of an attack, the rest is checked manually.
        public string? Location { get; set; }

        [SwaggerSchema("Specify the period, such as a year, date, temporal episode, etc.")]
        [JsonPropertyName("period")]
        [MaxLength(50)] // Just to prevent large volumes in case of an attack, the rest is checked manually.
        public string? Period { get; set; }

        [SwaggerSchema("Specify the job or sector for which the book is intended.")]
        [JsonPropertyName("job")]
        [MaxLength(50)] // Just to prevent large volumes in case of an attack, the rest is checked manually.
        public string? Job { get; set; }

        [SwaggerSchema("Specify the job title that the book is intended for.")]
        [JsonPropertyName("audience")]
        [MaxLength(50)] // Just to prevent large volumes in case of an attack, the rest is checked manually.
        public string? Audience { get; set; }
    }
}