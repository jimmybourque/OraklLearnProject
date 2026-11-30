using System.ComponentModel.DataAnnotations;

namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class SystemSettings
    {
        public int ChapterParalellismTop { get; set; } = 1;
        public int AudioBlocTargetTextLength { get; set; } = 300;
        public int AudioWordTimestampMaxMbChunkSize { get; set; } = 25;
        public int AudioMaxTextLength { get; set; } = 4096;
        public int SynopsysCountMaxTokens { get; set; } = 8;
        public int TryTolerance { get; set; } = 6;
        public int DefaultMaxTokens { get; set; } = 3000;
        public int ContentMaxTokens { get; set; } = 12000;
        public int TagsTokens { get; set; } = 1000;
        public int ChapterResumeTokens { get; set; } = 300;
        public int BookTitleTokens { get; set; } = 200;
        public int BookResumeTokens { get; set; } = 800;
        public string MaleVoice { get; set; }
        public string FemaleVoice { get; set; }
        public string[] RandomVoices { get; set; }
        public uint GargageCollectorChapterCount { get; set; }
        public uint MaxProcessingAudioThrottle { get; set; }
        public string DefaultBookImageUrl { get; set; }
        public int SectionQuizQuestionCount { get; set; }
        public int SectionQuizAnswerCount { get; set; }
        public ProcessorLimit[] ProcessorLimits { get; set; }
        public int MaximumProcessingDurationMinutes { get; set; }
        public int DefaultMaxMessageAgeSeconds { get; set; } = 30;
        public int PercentToleranceQuestionCount { get; set; }
        public ProcessorSettings[] ProcessorSettings { get; set; }
        public ExamsSettings Exam { get; set; }
        public uint ResourceMonitorInterval { get; set; }
        public uint MaxWordsIntroConclusion { get; set; }
    }

    public class ProcessorLimit
    {
        [MinLength(10)]
        public string Key { get; set; }

        [Range(1, int.MaxValue)]
        public int Daily { get; set; }

        [Range(1, int.MaxValue)]
        public int History { get; set; }

    }
}
