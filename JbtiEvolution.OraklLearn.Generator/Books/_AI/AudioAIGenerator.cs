using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Generator.Properties;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Inference.Models;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using NAudio.Wave;
using System.Reflection;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    internal class AudioAIGenerator
    {
        private const string CommonCatalogBlobPrefix = "common/";

        /// <summary>
        /// Limits the number of calls to the T service
        /// </summary>
        private static SemaphoreSlim? _maxAudioThrottle;
        private static readonly object _maxAudioThrottleLocker = new();

        private readonly SystemSettings _systemSettings;
        private readonly BookSettings _bookSettings;
        private readonly ITracable _tracer;
        private readonly IStorage _catalogBookStore;
        private readonly IStorage _workingBookStore;
        private readonly IInferenceScopes _inference;

        public string? AudioBookReference { get; private set; } = null;

        /// <summary>
        /// Counter that triggers memory recycling every n processed audio chapters.
        /// </summary>
        private static long _gcCollectChapter = 0;
        private static uint _gcCollectTrigger = 4;


        public AudioAIGenerator(SystemSettings systemSettings, BookSettings bookSettings,
            ITracable tracer, IStorage catalogBookStore, IStorage workingBookStore, IInferenceScopes inference)
        {
            ArgumentNullException.ThrowIfNull(systemSettings);
            ArgumentNullException.ThrowIfNull(bookSettings);
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(catalogBookStore);
            ArgumentNullException.ThrowIfNull(workingBookStore);
            ArgumentNullException.ThrowIfNull(inference);

            _systemSettings = systemSettings;
            _bookSettings = bookSettings;
            _tracer = tracer;
            _catalogBookStore = catalogBookStore;
            _workingBookStore = workingBookStore;
            _inference = inference;

            lock (_maxAudioThrottleLocker)
                _maxAudioThrottle ??= new((int)_systemSettings.MaxProcessingAudioThrottle);

            _gcCollectTrigger = _systemSettings.GargageCollectorChapterCount;
        }


        private static string ReplaceCodeByReference(string content)
        {
            string pattern = @"```(\w+)\s*[\r\n]+(.*?)```";
            return Regex.Replace(content, pattern, match =>
            {
                string code = match.Groups[1].Value;
                string phrase = string.Format(SystemCodesMessages.ReferToBookForExample, code);

                return $"\n\n{phrase}\n\n";

            }, RegexOptions.Singleline);
        }


        /// <summary>
        /// Attempt to generate an audio file with the text of the chapter.
        /// </summary>
        public bool CanGenerateChapterAudio(Guid jobId, Chapter chapter, SectionKinds kind)
        {
            const int MAX_WAIT_MINUTES = 10;
            if (!_maxAudioThrottle!.Wait(MAX_WAIT_MINUTES * 60 * 1000)) // Max 10 minutes
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.CanGenerateChapterAudioTimeout,
                    string.Format(SystemCodesMessages.CanGenerateChapterAudioTimeout, MAX_WAIT_MINUTES),
                    chapter.TaskId);
                return false;
            }

            try
            {
                string title;

                if (kind == SectionKinds.Content)
                    title = $"{SystemCodesMessages.ChapterLabel} \" {chapter.Index}: {chapter.Title}\"\n\n\n";
                else
                    title = $"{chapter.Title}\"\n\n\n";

                string pause = "[pause]\n[pause]";

                _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingAudioFile,
                    string.Format(SystemCodesMessages.GeneratingAudioFile, _systemSettings.AudioBlocTargetTextLength),
                    chapter.TaskId);


                // Split the chapter text into blocks given that the TTS service limits the number of characters.
                string content = ReplaceCodeByReference(chapter.Content!);

                string[] audioBlocks = TextBlockSplitterHelper.ExtractBlocks(content,
                    /* leave space for the chapter title to be added to the text */
                    _systemSettings.AudioBlocTargetTextLength - title.Length - pause.Length - 100,
                    _tracer);

                if (audioBlocks == null || audioBlocks.Length == 0)
                    return false;

                // Add the chapter title at the beginning so that it is part of the audio
                audioBlocks[0] = title + audioBlocks[0] + pause;

                // Generate the audio blocks
                List<Task<StorageUri>> tasks = [];

                for (int i = 0; i < audioBlocks.Length; i++)
                {
                    string extension;
                    IStorage storage;
                    StorageScopes scope;

                    // If there is only one block, name it as the final since it will not be merged.
                    // No need to name it by block.
                    if (audioBlocks.Length == 1)
                    {
                        extension = $"{chapter.TaskId.ToLower()}.{ObjectExtensions.ReleasedMp3}";
                        storage = _catalogBookStore;
                        scope = StorageScopes.Public;
                    }
                    else
                    {
                        extension = $"{chapter.TaskId.ToLower()}-block{i + 1}.mp3";
                        storage = _workingBookStore;
                        scope = StorageScopes.Working;
                    }

                    int cursor = i;

                    tasks.Add(Task.Run<StorageUri>(() =>
                    {
                        if (!CanGenerateAudio(audioBlocks[cursor], jobId, storage, chapter.TaskId,
                                extension, out string? audioUri))
                            return null;

                        return new StorageUri(audioUri!, scope);
                    }));
                }

                Task.WaitAll([.. tasks]);

                if (tasks.Any(task => task.Result == null))
                    return false;

                chapter.AudioChunkUris = [.. tasks.Select(t => t.Result)];

                // If an error has occurred, stop the processing
                if (chapter.AudioChunkUris!.Any(uri => string.IsNullOrWhiteSpace(uri?.Uri)))
                    return false;

                if (tasks.Any(t => t.Result == null))
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.ChapterAudioGenerationFailed,
                        SystemCodesMessages.ChapterAudioGenerationFailed, chapter.TaskId);
                    return false;
                }

                // Merge the blocks into a single audio file
                if (chapter.AudioChunkUris.Length > 1)
                {
                    if (!Mp3EditorHelper.CanMerge([.. chapter.AudioChunkUris], _tracer, jobId,
                            _workingBookStore, _catalogBookStore, $"{chapter.TaskId.ToLower()}.{ObjectExtensions.ReleasedMp3}",
                        chapter.TaskId, out string? audioUri))
                        return false;

                    chapter.AudioUri = new StorageUri(audioUri!, StorageScopes.Public);
                }
                else
                    chapter.AudioUri = chapter.AudioChunkUris[0];

                if (!CanGenerateChapterAudioSynchronization(jobId, chapter))
                    return false;

                return true;
            }
            catch
            {
                GC.Collect();
                throw;
            }
            finally
            {
                _maxAudioThrottle!.Release();

                // Trigger memory recycling every 3 processed chapters.
                long value = Interlocked.Increment(ref _gcCollectChapter);
                if (value % _gcCollectTrigger == 0)
                    GC.Collect();
            }
        }

        /// <summary>
        /// Creates a chapter sidecar containing word timestamps.
        /// </summary>
        private bool CanGenerateChapterAudioSynchronization(Guid jobId, Chapter chapter)
        {
            try
            {
                if (chapter.AudioUri?.Uri == null || chapter.AudioChunkUris == null || chapter.AudioChunkUris.Length == 0)
                {
                    // This case should never occurs
                    _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingAudioWordTimestampsIgnored,
                        SystemCodesMessages.GeneratingAudioWordTimestampsIgnored);
                    return false;
                }

                AudioSynchronization synchronization;

                using (Stream source = _catalogBookStore.ReadStream(_tracer, chapter.AudioUri.Uri, chapter.TaskId))
                {
                    if (source == null)
                        return false;

                    string temporaryFile = CopyToTemporaryFile(source);
                    try
                    {
                        long audioLength = new FileInfo(temporaryFile).Length;
                        long maxLen = _systemSettings.AudioWordTimestampMaxMbChunkSize * 1024L * 1024L;

                        // The final MP3 is the exact file played by the reader
                        if (audioLength <= maxLen)
                        {
                            _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingAudioWordTimestamps,
                                string.Format(SystemCodesMessages.GeneratingAudioWordTimestamps, audioLength, maxLen));

                            using FileStream transcriptionStream = new(temporaryFile, FileMode.Open, FileAccess.Read,
                                FileShare.Read, bufferSize: 1024 * 1024, options: FileOptions.SequentialScan);
                            synchronization = _inference.TranscribeAudio
                                .TranscribeAudio(transcriptionStream, $"{chapter.TaskId}.mp3",
                                    nameof(CanGenerateChapterAudioSynchronization)).Result;
                        }
                        else
                        {
                            _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingSegmentedAudioWordTimestamps,
                                string.Format(SystemCodesMessages.GeneratingSegmentedAudioWordTimestamps, audioLength, maxLen));

                            synchronization = CreateSynchronizationFromAudioChunks(chapter);
                        }
                    }
                    finally
                    {
                        TryDeleteTemporaryFile(temporaryFile);
                    }
                }

                string json = JsonTool.From(synchronization);

                IStorageReference reference = _catalogBookStore.Write(_tracer, jobId.ToString(),
                    System.Text.Encoding.UTF8.GetBytes(json), $"{chapter.TaskId.ToLower()}.{ObjectExtensions.AudioWordTimestamp}",
                    "application/json", chapter.TaskId, overwrite: true);

                if (string.IsNullOrWhiteSpace(reference?.Id))
                    return false;

                chapter.AudioSynchronizationUri = new StorageUri(reference.Id, StorageScopes.Public);
                return true;
            }
            catch (Exception)
            {
                throw;
            }
        }

        private AudioSynchronization CreateSynchronizationFromAudioChunks(Chapter chapter)
        {
            AudioSynchronization synchronization = new();
            double offsetSeconds = 0;

            for (int ichunk = 0; ichunk < chapter.AudioChunkUris!.Length; ichunk++)
            {
                var audioChunk = chapter.AudioChunkUris[ichunk];

                _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingChapterChunkAudioTimestamps,
                    string.Format(SystemCodesMessages.GeneratingChapterChunkAudioTimestamps, chapter.TaskId, ichunk));

                IStorage storage = audioChunk.Scopes == StorageScopes.Public
                    ? _catalogBookStore
                    : _workingBookStore;

                using Stream source = storage.ReadStream(_tracer, audioChunk.Uri, chapter.TaskId);
                if (source == null)
                    throw new InvalidOperationException($"Audio chunk not found: {audioChunk.Uri}");

                string temporaryFile = CopyToTemporaryFile(source);
                AudioSynchronization blockSynchronization;
                TimeSpan duration;
                try
                {
                    using (FileStream durationStream = new(temporaryFile, FileMode.Open, FileAccess.Read,
                        FileShare.Read, bufferSize: 1024 * 1024, options: FileOptions.SequentialScan))
                    using (Mp3FileReader reader = new(durationStream))
                        duration = reader.TotalTime;

                    using FileStream transcriptionStream = new(temporaryFile, FileMode.Open, FileAccess.Read,
                        FileShare.Read, bufferSize: 1024 * 1024, options: FileOptions.SequentialScan);
                    blockSynchronization = _inference.TranscribeAudio
                        .TranscribeAudio(transcriptionStream, $"{chapter.TaskId}.mp3",
                            nameof(CreateSynchronizationFromAudioChunks)).Result;
                }
                finally
                {
                    TryDeleteTemporaryFile(temporaryFile);
                }

                synchronization.Words.AddRange(blockSynchronization.Words.Select(word => new AudioSynchronizationWord
                {
                    Text = word.Text,
                    Start = word.Start + offsetSeconds,
                    End = word.End + offsetSeconds
                }));

                offsetSeconds += duration.TotalSeconds;
            }

            return synchronization;
        }

        private static string CopyToTemporaryFile(Stream source)
        {
            string temporaryFile = Path.Combine(Path.GetTempPath(), $"orakllearn-audio-{Guid.NewGuid():N}.mp3");
            try
            {
                using FileStream target = new(temporaryFile, FileMode.CreateNew, FileAccess.Write,
                    FileShare.Read, bufferSize: 1024 * 1024, options: FileOptions.SequentialScan);
                source.CopyTo(target, 1024 * 1024);
                return temporaryFile;
            }
            catch
            {
                TryDeleteTemporaryFile(temporaryFile);
                throw;
            }
        }

        private static void TryDeleteTemporaryFile(string path)
        {
            try { File.Delete(path); }
            catch { /* Do not hide the audio processing result. */ }
        }

        /// <summary>
        /// Calls the TTS API to generate an audio file from the provided text.
        /// </summary>
        public bool CanGenerateAudio(string text, Guid jobId, IStorage storage,
            string? taskId, string extension, out string? audioUri)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingAudioBlockFile,
                string.Format(SystemCodesMessages.GeneratingAudioBlockFile, text.Length), taskId);

            text = SanitizeText(text);

            if (text.Length > _systemSettings.AudioMaxTextLength)
            {
                int originalLength = text.Length;
                text = TruncateAtSentenceBoundary(text, _systemSettings.AudioMaxTextLength);

                _tracer.TraceEvent(Severity.Advisor, SystemCodes.AudioTextLengthViolation,
                    string.Format(SystemCodesMessages.AudioTextLengthViolation,
                        originalLength, _systemSettings.AudioMaxTextLength),
                    taskId);
            }

            RequestAudio request = new()
            {
                Model = _inference.Audio.Model,
                Voice = BookSettings.GetVoiceCode(_systemSettings, _bookSettings.Voice),
                Input = text
            };

            string methodName = MethodBase.GetCurrentMethod()?.Name ?? "CanGenerateAudio";

            byte[] audio = _inference.Audio.GenerateAudio(request, methodName).Result;

            if (audio == null || audio.Length == 0)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ReviewGenerateAudioFailed,
                    SystemCodesMessages.ReviewGenerateAudioFailed, taskId);
                audioUri = null;
                return false;
            }

            var reference = storage.Write(_tracer, jobId.ToString(), audio, extension, "audio/mpeg3", taskId);

            if (string.IsNullOrWhiteSpace(reference?.Id))
            {
                audioUri = null;
                return false;
            }

            audioUri = reference.Id;
            return true;
        }


        /// <summary>
        /// Remove unnecessary information from the text before sending it to the AI.
        /// </summary>
        private static string SanitizeText(string text)
        {
            // Remove the custom tag ACR for acronyms
            var pattern = @"\[\[acr\s+def=(.*?)\]\](.*?)\[\[/acr\]\]";
            var regex = new Regex(pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

            text = regex.Replace(text, match =>
            {
                string definition = match.Groups[1].Value.Trim();
                string term = match.Groups[2].Value.Trim();

                if (definition.ToLower() != term.ToLower())
                    //return $"{term} ({definition})";
                    return $"{term}, {definition}, ";
                else
                    return $"{term}";
            });

            return text;
        }

        /// <summary>
        /// Limits text to the provider's maximum length without ending in the
        /// middle of a sentence when a sentence boundary is available.
        /// </summary>
        private static string TruncateAtSentenceBoundary(string text, int maximumLength)
        {
            if (maximumLength <= 0)
                return string.Empty;

            if (text.Length <= maximumLength)
                return text;

            int boundary = -1;
            for (int index = maximumLength - 1; index >= 0; index--)
            {
                if (text[index] is '.' or '!' or '?' or '\u2026')
                {
                    boundary = index + 1;
                    break;
                }
            }

            return text[..(boundary > 0 ? boundary : maximumLength)].TrimEnd();
        }


        /// <summary>
        /// Merge all audio files to create an audiobook with all the book's content.
        /// </summary>
        public bool CanGenerateAudioBook(Guid jobId, Book book)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.TransfertAudioBook, SystemCodesMessages.TransfertAudioBook);

            List<StorageUri> audioUris = [
                new($"{CommonCatalogBlobPrefix}{Templates.LegalNoticeAudioUrl}", StorageScopes.Public),
                book.AudioSummaryUri,
                book.AudioTitleUri
            ];

            foreach (var section in book.Sections)
            {
                bool isIntro = book.Sections.First().Equals(section);
                bool isConclusion = book.Sections.Last().Equals(section);

                // Quote the section title for a content chapter.
                if (!isIntro && !isConclusion && section.AudioUri == null)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.MissingSectionAudio,
                        SystemCodesMessages.MissingSectionAudio, section.TaskId);
                    return false;
                }

                // Do not quote the intro and conclusion sections.
                if ((isIntro || isConclusion) && section.AudioUri != null)
                {
                    _tracer.TraceEvent(Severity.Error, SystemCodes.SectionAudioForbiddenForSynthesis,
                        SystemCodesMessages.SectionAudioForbiddenForSynthesis, section.TaskId);
                    return false;
                }

                if (!isIntro && !isConclusion)
                    audioUris.Add(section.AudioUri!);

                foreach (var chapter in section.Chapters)
                    if (!(chapter.AudioChunkUris?.Length > 0))
                        return false;
                    else
                        audioUris.AddRange(chapter.AudioChunkUris!);
            }

            if (!Mp3EditorHelper.CanMerge(audioUris, _tracer, jobId,
                    _workingBookStore, _catalogBookStore,
                    $"book.{ObjectExtensions.ReleasedMp3}",
                    null, out string? audioUri))
                return false;

            book.AudioUri = new StorageUri(audioUri!, StorageScopes.Public);
            AudioBookReference = audioUri!;

            _tracer.TraceEvent(Severity.Information, SystemCodes.TransfertAudioBookUrl, audioUri!);
            return true;
        }

        /// <summary>
        /// Attempt to generate the audio file that announces the book title.
        /// </summary>
        public bool CanGenerateBookTitleAudio(Guid jobId, Book book)
        {
            if (!_bookSettings.AudioEnabled)
                return true;

            string title = $"{SystemCodesMessages.ListenBook} \"{book.Title}\"";
            string pause = "[pause]\n[pause]";

            _tracer.TraceEvent(Severity.Information,
                SystemCodes.GeneratingAudioTitleFile, SystemCodesMessages.GeneratingAudioTitleFile);

            if (!CanGenerateAudio(title + pause, jobId, _workingBookStore, null, "book-title.mp3", out string? audioUri))
                return false;

            book.AudioTitleUri = new(audioUri!, StorageScopes.Working);
            return true;
        }

        /// <summary>
        /// Attempt to generate the audio file that summarizes the book.
        /// </summary>
        public bool CanGenerateBookSummaryAudio(Guid jobId, Book book)
        {
            if (!_bookSettings.AudioEnabled)
                return true;

            string summary = $"{SystemCodesMessages.Present}\n[pause]\n[pause]\n{book.Summary}";
            string pause = "[pause]\n[pause]\n[pause]";

            _tracer.TraceEvent(Severity.Information,
                SystemCodes.GeneratingAudioSummaryFile, SystemCodesMessages.GeneratingAudioSummaryFile);

            if (!CanGenerateAudio(summary + pause, jobId, _workingBookStore, null, "book-summary.mp3", out string? audioUri))
                return false;

            book.AudioSummaryUri = new(audioUri!, StorageScopes.Working);
            return true;
        }

        /// <summary>
        /// Attempt to generate an audio file with the text of the section.
        /// </summary>
        public bool CanGenerateSectionAudio(Guid jobId, Section section)
        {
            string title = $"\n[pause]\n{SystemCodesMessages.SectionLabel} \" {section.Title}\"\n[pause]\n";

            _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingAudioFile,
                string.Format(SystemCodesMessages.GeneratingAudioFile, _systemSettings.AudioBlocTargetTextLength),
                section.TaskId);

            if (!CanGenerateAudio(title, jobId, _workingBookStore, section.TaskId,
                    $"{section.TaskId.ToLower()}-title.mp3", out string? audioUri))
                return false;

            if (string.IsNullOrEmpty(audioUri))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.SectionAudioGenerationFailed,
                    SystemCodesMessages.SectionAudioGenerationFailed, section.TaskId);
                return false;
            }

            section.AudioUri = new(audioUri!, StorageScopes.Working);
            return true;
        }
    }
}
