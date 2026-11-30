using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Generator.Financial;
using JbtiEvolution.OraklLearn.Generator.Tracing;
using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.Security.Networking;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Rendering;
using JbtiEvolution.OraklLearn.Types.Storing;
using System.Diagnostics;
using System.Text;


namespace JbtiEvolution.OraklLearn.Generator.Books
{
    public class BookGenerator
    {
        public class Data
        {
            public readonly string Started;
            public readonly string Username;
            public readonly string CreatedAt;
            public readonly Guid TransactionId;

            public States State { get; internal set; }
            public string BookTitle { get; internal set; }

            public IStorageReference? ReleasedMDBookReference { get; internal set; }
            public IStorageReference? InitialMDBookReference { get; internal set; }

            public Book WorkingBook { get; set; }

            public Data(Guid transactionId, string createdAt, string username)
            {
                Started = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                Username = username;
                CreatedAt = createdAt;
                TransactionId = transactionId;
                Reset();
            }

            public void Reset()
            {
                State = States.Pending;
                BookTitle = "2";
                ReleasedMDBookReference = null;
                InitialMDBookReference = null;
                WorkingBook = new();
            }
        }

        private readonly SystemSettings _systemSettings;
        private readonly BookSettings _bookSettings;
        private readonly BookTracer _bookTracer;
        private readonly TracerList _tracers;
        private readonly AudioAIGenerator _audioAi;
        private readonly ImageAIGenerator _imageAi;
        private readonly TextAIGenerator _textAi;
        private readonly TocBuilder _toc;
        private readonly IStorage _catalogBookStore;
        private readonly IStorage _workingBookStore;
        private readonly IPricingCalculable _calculator;
        private readonly ContentTypeProcessing _contentTypes;
        private readonly IBookRenderable _jsonRenderer;
        private readonly IBookRenderable _pdfRenderer;
        private readonly IBookRenderable _epubRenderer;
        private readonly CancellationToken _cancellationToken;
        private Book? _book;
        private readonly Book? _userDefinedBook;


        public Data DataContext { get; private set; }

        private int _maxExternalReferences = 6;
        public int MaxExternalReferences
        {
            get { return _maxExternalReferences; }
            set
            {
                const int MIN = 2;
                const int MAX = 15;

                if (value < 2 || value > 15)
                    throw new ArgumentOutOfRangeException(nameof(MaxExternalReferences), $"{value} is out of range [{MIN}:{MAX}]");

                _maxExternalReferences = value;
            }
        }

        private bool WithText { get { return (_contentTypes & ContentTypeProcessing.Text) != ContentTypeProcessing.None; } }
        private bool WithBookImage { get { return (_contentTypes & ContentTypeProcessing.MainBookImage) != ContentTypeProcessing.None; } }
        private bool WithChapterImage { get { return (_contentTypes & ContentTypeProcessing.ChapterHeaderImage) != ContentTypeProcessing.None; } }
        private bool WithAudio { get { return (_contentTypes & ContentTypeProcessing.AudioBook) != ContentTypeProcessing.None; } }


        public BookGenerator(Guid transactionId, ContentTypeProcessing contentTypes,
            string createdAt, string username, Book? book,
            SystemSettings systemSettings, BookSettings bookSettings, TracerList tracers,
            IInferenceScopes inference, IBookRenderable jsonRenderer, IBookRenderable epubRenderer,
            IPricingCalculable calculator, IBookRenderable pdfRenderer,
            IStorage catalogBookStore, IStorage workingBookStore, IStorage tracingStorage,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentNullException(username);

            ArgumentNullException.ThrowIfNull(systemSettings);
            ArgumentNullException.ThrowIfNull(bookSettings);
            ArgumentNullException.ThrowIfNull(catalogBookStore);
            ArgumentNullException.ThrowIfNull(workingBookStore);
            ArgumentNullException.ThrowIfNull(tracingStorage);
            ArgumentNullException.ThrowIfNull(systemSettings);
            ArgumentNullException.ThrowIfNull(jsonRenderer);
            ArgumentNullException.ThrowIfNull(inference);
            ArgumentNullException.ThrowIfNull(epubRenderer);
            ArgumentNullException.ThrowIfNull(createdAt);
            ArgumentNullException.ThrowIfNull(calculator);
            ArgumentNullException.ThrowIfNull(pdfRenderer);

            if (systemSettings.ChapterParalellismTop < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(systemSettings.ChapterParalellismTop),
                    systemSettings.ChapterParalellismTop,
                    string.Format(SystemCodesMessages.MustBeGreaterThanZero, nameof(systemSettings.ChapterParalellismTop)));
            }

            DataContext = new(transactionId, createdAt, username);

            _contentTypes = contentTypes;
            _userDefinedBook = book;
            _book = JsonTool.Clone(book);
            _systemSettings = systemSettings;
            _bookSettings = bookSettings;
            _catalogBookStore = catalogBookStore;
            _tracers = tracers;
            _workingBookStore = workingBookStore;
            _jsonRenderer = jsonRenderer;
            _pdfRenderer = pdfRenderer;
            _epubRenderer = epubRenderer;
            _cancellationToken = cancellationToken;

            if (!tracers.Tracers.Any(t => t is BookTracer))
                throw new ArgumentException($"Missing {typeof(BookTracer).Name} from {typeof(TracerList).Name}");

            _bookTracer = (BookTracer)tracers.Tracers.Where(t => t is BookTracer).First();
            _calculator = calculator;

            inference.TraceModels();
            TraceContentTypes();

            _audioAi = new(_systemSettings, _bookSettings, _tracers, _catalogBookStore, workingBookStore, inference);
            _imageAi = new(_tracers, _catalogBookStore, inference, cancellationToken);
            _textAi = new(_systemSettings, _bookSettings, _tracers, inference, cancellationToken);
            _toc = new(_bookSettings, _tracers);
        }


        /// <summary>
        /// Generate a book for the given job ID, with retry tolerance and validation checks. 
        /// Handles errors gracefully and updates book state and user billing upon success. 
        /// Traces all execution steps and logs important system events for auditing.
        /// </summary>
        public async Task ProcessAsync(Guid jobId)
        {
            try
            {
                int tryStep = 1;

                while (tryStep <= _systemSettings.TryTolerance)
                {
                    _cancellationToken.ThrowIfCancellationRequested();

                    _tracers.TraceEvent(Severity.Information, SystemCodes.BookGenerationScheduled,
                        SystemCodesMessages.BookGenerationScheduled);


                    // Calculation on the website side compared with that of the local system.
                    _calculator.Reset(); // Reset in case it is a second try
                    if (!_calculator.CanPreauthorized(jobId))
                        break;


                    // Validate whether the subject complies with the content usage policies
                    if (WithText && !_textAi.IsSubjectPoliciesCompliance())
                        break;

                    (byte[]? document, byte[]? pdf, byte[]? epub) = await GenerateBookAsync(jobId);

                    // Validate the tolerance to schedule a new job for the subject in case of failure.
                    if (_bookTracer.HasError && tryStep == _systemSettings.TryTolerance)
                    {
                        _tracers.TraceEvent(Severity.Error, SystemCodes.TryToleranceReached,
                            string.Format(SystemCodesMessages.TryToleranceReached, _systemSettings.TryTolerance));
                        break;
                    }


                    // Success! A book has been produced
                    if (!_bookTracer.HasError)
                    {
                        SaveRenderedBook(jobId, _pdfRenderer, pdf!);
                        SaveRenderedBook(jobId, _epubRenderer, epub!);                        
                        UpdateUserProfile(jobId, _jsonRenderer, document!);
                        break;
                    }


                    // Take into account that an error may occur after attempting to update the profile.
                    if (_bookTracer.HasHttpError() || _bookTracer.HasFatalError())
                        break;


                    tryStep++;


                    // Clean the previous files if the job is retried.
                    if (tryStep > 1)
                    {
                        if (!ClearAllFile(jobId))
                            break;

                        // Reset the
                        if (_userDefinedBook != null)
                            _book = JsonTool.Clone(_userDefinedBook);
                        else
                            _book = null;

                        DataContext.Reset();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                DataContext.State = States.Error;
                throw;
            }
            catch (Exception ex)
            {
                _tracers.TraceEvent(Severity.Information, SystemCodes.BookProcessingUnmanagedError, ex.GetInnerException());
            }
            finally
            {
                await _bookTracer.StopSync();
            }

            // Ensures that the latest data is saved.
            DataContext.State = DataContext.ReleasedMDBookReference != null ? States.Completed : States.Error;
        }

        private bool ClearAllFile(Guid jobId)
        {
            _catalogBookStore.DeleteWithPrefix(_tracers, jobId.ToString().ToLower());
            _workingBookStore.DeleteWithPrefix(_tracers, jobId.ToString().ToLower());

            return _tracers.HasError;
        }


        /// <summary>
        /// Generate a book according to the user's criteria.
        /// </summary>
        private async Task<(byte[]?, byte[]?, byte[]?)> GenerateBookAsync(Guid jobId)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            Stopwatch sw = new();
            sw.Start();

            try
            {
                DataContext.WorkingBook = new()
                {
                    Bid = jobId,
                    Language = _bookSettings.Language,
                    Created = DateTime.Now
                };


                // Either uses the user-defined text content or generates new content automatically.
                if (WithText)
                {
                    if (!_toc.CanPrepareBookStructure(DataContext.WorkingBook)
                        || !_textAi.CanGenerateBookTitle(DataContext.WorkingBook))
                        return (null, null, null);

                    if (!_textAi.CanGenerateBookTags(DataContext.WorkingBook)
                        || !_textAi.CanGenerateBookResume(DataContext.WorkingBook))
                        return (null, null, null);
                }
                else
                {
                    // Make a copy because the data will be updated by the generator.
                    var book = JsonTool.Clone(_book)!;

                    DataContext.WorkingBook.Sections = book.Sections;
                    DataContext.WorkingBook.Tags = book.Tags;
                    DataContext.WorkingBook.Summary = book.Summary;
                    DataContext.WorkingBook.Title = book.Title!;

                    _tracers.TraceEvent(Severity.Information, SystemCodes.BookTitle, $"\"{DataContext.WorkingBook.Title}\"");
                }

                if (WithBookImage)
                {
                    // The book image selection flow prioritizes the user-defined image. If no user-defined
                    // image is available, it uses the AI-generated image (if the user has enabled that option).
                    // Otherwise, it falls back to the default book image.

                    if (_userDefinedBook?.ImageUri?.Uri != null) // User defined image from the book editor
                    {
                        const string taskId = "BK0000";

                        // Copy the image from the cache storage to the content storage and update the book image uri.
                        byte[] buffer = await DownloadCachedFileBytesAsync(_userDefinedBook.ImageUri.Uri, taskId);

                        if (buffer == null)
                            return (null, null, null);

                        var reference = _catalogBookStore.Write(_tracers, jobId.ToString(), buffer, "book.jpeg", "image/jpeg", taskId);

                        if (string.IsNullOrWhiteSpace(reference?.Id))
                            return (null, null, null);

                        DataContext.WorkingBook!.ImageUri = new(reference.Id, StorageScopes.Public);
                    }
                    else if (_bookSettings.BookImageEnabled)
                    {
                        if (!_imageAi.CanGenerateBookImage(jobId, DataContext.WorkingBook, ObjectExtensions.ReleasedJpeg))
                            return (null, null, null);
                    }
                    else // When the orakllearn-image is disabled and there is no user defined image, the default book image is used.
                    {
                        DataContext.WorkingBook!.ImageUri = new StorageUri(_systemSettings.DefaultBookImageUrl, StorageScopes.Public);
                    }
                }


                if (!await GenerateChaptersAsync(jobId, DataContext.WorkingBook))
                    return (null, null, null);


                if (_bookSettings.QuizEnabled && !_textAi.CanGenerateSectionQuiz(DataContext.WorkingBook))
                    return (null, null, null);


                // Either generates new audio or does not reuse existing audio, as it may have changed.
                if (WithAudio && _bookSettings.AudioEnabled)
                {
                    List<Task<bool>> tasks = [];

                    tasks.Add(Task.Run(() => _audioAi.CanGenerateBookSummaryAudio(jobId, DataContext.WorkingBook), _cancellationToken));
                    tasks.Add(Task.Run(() => _audioAi.CanGenerateBookTitleAudio(jobId, DataContext.WorkingBook), _cancellationToken));

                    bool[] audioResults = await Task.WhenAll(tasks);
                    if (audioResults.Any(result => !result))
                        return (null, null, null);

                    if (!_audioAi.CanGenerateAudioBook(jobId, DataContext.WorkingBook))
                        return (null, null, null);
                }


                if (!CanWriteInitialMDJsonBook(jobId))
                    return (null, null, null);


                // Generate the released Json Book
                byte[] document = _jsonRenderer.RenderOutput(jobId, DataContext.WorkingBook);
                byte[] pdf = _pdfRenderer.RenderOutput(jobId, DataContext.WorkingBook);
                byte[] epub = _epubRenderer.RenderOutput(jobId, DataContext.WorkingBook);


                // Retain the organic version of the book
                _tracers.TraceBook(DataContext.WorkingBook);
                return (document, pdf, epub);
            }
            finally
            {
                sw.Stop();

                _tracers.TraceEvent(Severity.Information, SystemCodes.BookGenerationTotalDuration,
                    string.Format(SystemCodesMessages.BookGenerationTotalDuration, sw.ToString()));
            }
        }


        public async Task<byte[]> DownloadCachedFileBytesAsync(string url, string taskId)
        {
            try
            {
                return await ImageDownloader.DownloadAsync(url, _cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _tracers.TraceEvent(Severity.Error, SystemCodes.DownloadCachedImageFailed, SystemCodesMessages.DownloadCachedImageFailed, taskId);
                _tracers.TraceEvent(Severity.Error, SystemCodes.DownloadCachedImageFailed, ex.Message, taskId);
                return null;
            }
        }

        /// <summary>
        /// Generate the content for each chapter of the book.
        /// </summary>
        private async Task<bool> GenerateChaptersAsync(Guid jobId, Book book)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (_systemSettings.ChapterParalellismTop < 1)
                throw new InvalidOperationException(
                    string.Format(SystemCodesMessages.MustBeGreaterThanZero, nameof(_systemSettings.ChapterParalellismTop)));

            List<Task<bool>> tasks = [];

            // Wait until the number of running tasks is less than the allowed maximum.
            async Task<bool> CanContinueAsync()
            {
                do
                {
                    // If an error is detected, stop everything
                    if (tasks.Any(t => t.Status == TaskStatus.Faulted || t.Status == TaskStatus.Canceled))
                        return false;

                    // If a task is complete and the result is false
                    foreach (Task<bool> task in tasks)
                    {
                        if (task.IsCompletedSuccessfully && !await task)
                            return false;
                    }

                    tasks = [.. tasks.Where(t => t.Status == TaskStatus.Running ||
                        t.Status == TaskStatus.Created ||
                        t.Status == TaskStatus.WaitingForActivation ||
                        t.Status == TaskStatus.WaitingToRun)];

                    await Task.Delay(100, _cancellationToken);
                }
                while (tasks.Count >= _systemSettings.ChapterParalellismTop);

                return true;
            }


            bool stopNow = false;

            foreach (var section in DataContext.WorkingBook!.Sections)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                SectionKinds kind = DataContext.WorkingBook.Sections.First().Equals(section) ? SectionKinds.Introduction :
                    DataContext.WorkingBook.Sections.Last().Equals(section) ? SectionKinds.Conclusion : SectionKinds.Content;

                if (kind == SectionKinds.Content)
                    tasks.Add(Task.Run(() => GenerateSection(jobId, section), _cancellationToken));

                foreach (var chapter in section.Chapters)
                {
                    if (!await CanContinueAsync())
                    {
                        stopNow = true;
                        break;
                    }

                    tasks.Add(Task.Run(() => GenerateChapterAsync(jobId, book, section, chapter, kind), _cancellationToken));
                }

                if (stopNow)
                    break;
            }

            bool[] chapterResults = await Task.WhenAll(tasks);
            if (chapterResults.Any(result => !result))
                return false;

            return true;
        }


        /// <summary>
        /// Generation of a chapter section's content using Task.Run().
        /// </summary>
        private bool GenerateSection(Guid jobId, Section section)
        {
            try
            {
                _cancellationToken.ThrowIfCancellationRequested();
                _tracers.TraceEvent(Severity.Information, SystemCodes.GenerateSectionContent,
                    SystemCodesMessages.GenerateSectionContent, section.TaskId);

                _tracers.TraceEvent(Severity.Information, SystemCodes.SectionTitle,
                    section.Title, section.TaskId);

                if (WithAudio && _bookSettings.AudioEnabled)
                {
                    if (!_audioAi.CanGenerateSectionAudio(jobId, section))
                        return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                throw;
            }
        }


        /// <summary>
        /// Generates all chapter content, including text, images, and audio.
        /// </summary>
        private async Task<bool> GenerateChapterAsync(Guid jobId, Book book, Section section, Chapter chapter, SectionKinds kind)
        {
            try
            {
                _cancellationToken.ThrowIfCancellationRequested();
                Stopwatch sw = new();
                sw.Start();

                _tracers.TraceEvent(Severity.Information, SystemCodes.AsyncGenerateChapterStartTask,
                    SystemCodesMessages.AsyncGenerateChapterStartTask, chapter.TaskId);


                if (WithText)
                {
                    _cancellationToken.ThrowIfCancellationRequested();

                    _tracers.TraceEvent(Severity.Information, SystemCodes.GenerateChapterContent,
                        string.Format(SystemCodesMessages.GenerateChapterContent, _bookSettings.Verbosity), chapter.TaskId);

                    // 1. Generate the chapter's content
                    // 2. Restructure the text, make a first text review, style uniforme, add missing word, etc.
                    // 3. Simplify the text to make it easier to read.
                    if (!_textAi.CanGenerateChapterContent(DataContext.WorkingBook, section, chapter, kind))
                        return false;

                    if (kind == SectionKinds.Content)
                    {
                        if (!_textAi.CanOptimizeChapterContent(chapter) || !_textAi.CanSimplifyChapterContent(chapter, kind))
                            return false;
                    }
                    else if (kind == SectionKinds.Introduction || kind == SectionKinds.Conclusion)
                    {
                        if (!_textAi.CanUseMarkdown(chapter, kind))
                            return false;
                    }
                }


                // Independent parallel tasks
                {
                    List<Task<bool>> tasks = [];

                    // The chapter images will be generated based on the chapter summary.
                    if (WithChapterImage && _bookSettings.ChapterImageEnabled)
                        // Pre-processes data before generating the image.
                        tasks.Add(Task.Run(() => _textAi.CanSummarizeChapter(chapter), _cancellationToken));

                    // If required, identifies external sources.
                    if (_bookSettings.SourceEnabled && kind == SectionKinds.Content)
                        tasks.Add(Task.Run(() => _textAi.CanListExternalBookSources(jobId, book, section, chapter, _maxExternalReferences), _cancellationToken));

                    bool[] chapterTaskResults = await Task.WhenAll(tasks);
                    if (chapterTaskResults.Any(result => !result)) return false;
                }


                // Estimate the reading time for the chapter
                chapter.ReadingTime = chapter.Content!.EstimateReadingTime();


                if (WithAudio && _bookSettings.AudioEnabled)
                {
                    if (!_audioAi.CanGenerateChapterAudio(jobId, chapter, kind))
                        return false;
                }


                if (WithChapterImage)
                {
                    // Do not generate an image for the introduction and conclusion
                    if (kind != SectionKinds.Introduction && kind != SectionKinds.Conclusion)
                    {
                        // The chapter image selection flow prioritizes the user-defined image. If no user-defined
                        // image is available, it uses the AI-generated image (if the user has enabled that option).
                        // Otherwise, no image is set for the chapter.
                        if (chapter.ImageUri?.Uri != null) // User defined image from the book editor
                        {
                            // Copy the image from the cache storage to the content storage and update the book image uri.
                            byte[] buffer = await DownloadCachedFileBytesAsync(chapter.ImageUri.Uri, chapter.TaskId);

                            if (buffer == null)
                                return false;

                            var reference = _catalogBookStore.Write(_tracers, jobId.ToString(), buffer,
                                $"{chapter.TaskId.ToLower()}.jpeg", "image/jpeg", chapter.TaskId);

                            if (reference is null || string.IsNullOrWhiteSpace(reference.Id))
                                return false;

                            chapter!.ImageUri = new(reference.Id, StorageScopes.Public);
                        }
                        else if (_bookSettings.ChapterImageEnabled)
                        {
                            if (!_imageAi.GenerateChapterImage(jobId, chapter, ObjectExtensions.ReleasedJpeg))
                                return false;
                        }
                        else
                            chapter!.ImageUri = null;
                    }
                }


                // Tag the acronyms after the audio and image generation because the
                // tags might distort the interpretation.
                if (WithText)
                {
                    if (!_textAi.CanTagAcronyms(DataContext.WorkingBook, section, chapter))
                        return false;
                }


                sw.Stop();

                _tracers.TraceEvent(Severity.Information, SystemCodes.AsyncGenerateChapterEndTask,
                    SystemCodesMessages.AsyncGenerateChapterEndTask, chapter.TaskId);

                _tracers.TraceEvent(Severity.Information, SystemCodes.AsyncGenerateChapterDuration,
                    string.Format(SystemCodesMessages.AsyncGenerateChapterDuration, sw.ToString()), chapter.TaskId);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                throw;
            }
        }


        /// <summary>
        /// Keep a copy of the original Markdown format and multimedia references before processing the book.
        /// </summary>
        private bool CanWriteInitialMDJsonBook(Guid jobId)
        {
            _tracers.TraceEvent(Severity.Information, SystemCodes.KeepOriginalJsonBook, SystemCodesMessages.KeepOriginalJsonBook);

            string json = JsonTool.From(DataContext.WorkingBook);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            DataContext.InitialMDBookReference = _catalogBookStore.Write(_tracers, jobId.ToString(), bytes, ObjectExtensions.InitialMarkdown, "application/json");

            string url = DataContext.InitialMDBookReference?.Id?.ToString() ?? "no-url";
            _tracers.TraceEvent(Severity.Information, SystemCodes.InitialMDBookUrl, url);
            return true;
        }


        /// <summary>
        /// Updates the user profile by adding a reference to the generated book and claiming the cost of the processing.
        /// </summary>
        private void BillProfile(Guid jobId)
        {
            UserContent entry = new()
            {
                Title = _bookTracer.ImmuableBooks.Last().Book?.Title ?? "N/D",
                Bid = jobId,
                Created = _bookTracer.ImmuableBooks.Last().DateTime,
                Kind = ContentKinds.Book
            };

            _calculator.CanClaim(jobId, GetType(), entry);
        }


        /// <summary>
        /// Adds the book to the user's profile and subtracts the credit cost.
        /// </summary>
        private void UpdateUserProfile(Guid jobId, IBookRenderable renderer, byte[] document)
        {
            DataContext.ReleasedMDBookReference = _catalogBookStore.Write(_tracers, jobId.ToString(), document,
                renderer.FileExtension, renderer.ContentType);

            string? reference = DataContext.ReleasedMDBookReference?.Id?.ToString() ?? "no-ref";
            _tracers.TraceEvent(Severity.Information, SystemCodes.ReleasedBid, reference);

            // Cannot bill the profile if the book could not be added
            if (DataContext.ReleasedMDBookReference?.Id == null || string.IsNullOrWhiteSpace(DataContext.Username))
            {
                _tracers.TraceEvent(Severity.Error, SystemCodes.SavingReleasedBookFailed, SystemCodesMessages.SavingReleasedBookFailed);
                return;
            }

            BillProfile(jobId);
        }

        /// <summary>
        /// Adds the rendered book to the storage (ie. PDF, EPUB)
        /// </summary>
        private void SaveRenderedBook(Guid jobId, IBookRenderable renderer, byte[] document)
        {
            string? filename = DataContext?.WorkingBook?.Title?.ToSafeFilename(renderer.FileExtension);

            var fileRef = _catalogBookStore.Write(_tracers, jobId.ToString(), document,
                renderer.FileExtension, renderer.ContentType, filename: filename);

            string? reference = fileRef?.Id?.ToString() ?? "no-ref";
            _tracers.TraceEvent(Severity.Information, SystemCodes.ReleasedRenderedBook, reference);
        }

        /// <summary>
        /// Traces all enabled content types to be processed.
        /// </summary>
        private void TraceContentTypes()
        {
            StringBuilder sb = new($"{typeof(ContentTypeProcessing).Name}=");
            var add = (string text) => sb.Length == 0 ? sb.Append(text) : sb.Append($", {text}");

            if (WithText) add(Enum.GetName(ContentTypeProcessing.Text)!);
            if (WithBookImage) add(Enum.GetName(ContentTypeProcessing.MainBookImage)!);
            if (WithChapterImage) add(Enum.GetName(ContentTypeProcessing.ChapterHeaderImage)!);
            if (WithAudio) add(Enum.GetName(ContentTypeProcessing.AudioBook)!);

            _tracers.TraceEvent(Severity.Information, SystemCodes.ContentTypeProcessingEnabled, sb.ToString());
        }
    }
}
