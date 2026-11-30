using JbtiEvolution.OraklLearn.OpenAI;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.ComponentModel;

namespace JbtiEvolution.OraklLearn.Generator.Tracing
{
    public class BookTracer : ITracable
    {
        public delegate void OnSaveDelegate(string[] logs, List<BookEntry> book);
        public event OnSaveDelegate? OnSave;
        private readonly BackgroundWorker _workerSave;
        private readonly List<BookLogEntry> _immuableLogs = [];

        public List<LogEntry> Logs { get; private set; } = [];
        public List<BookEntry> ImmuableBooks { get; set; } = [];

        public List<string> LogsStrings { get; private set; } = [];

        public bool HasError { get { lock (Logs) return Logs.Any(l => l.Severity == Severity.Error); } }

        public BookTracer()
        {
            _workerSave = new();
            _workerSave.WorkerSupportsCancellation = true;
            _workerSave.DoWork += _workerSave_DoWork;
        }

        public void StartSync()
        {
            _workerSave.RunWorkerAsync();

            while (!_workerSave.IsBusy)
                Thread.Sleep(100);
        }

        public async Task StopSync()
        {
            if (_workerSave.IsBusy)
                _workerSave.CancelAsync();

            while (_workerSave.IsBusy)
                await Task.Delay(100);
        }

        private void _workerSave_DoWork(object? sender, DoWorkEventArgs e)
        {
            while (!_workerSave.CancellationPending)
            {
                Task.Delay(3000).GetAwaiter().GetResult();

                if (_workerSave.CancellationPending)
                    break;

                TriggerSave();
                Task.Delay(3000).GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// Trigger the saving of logs every 10 seconds
        /// </summary>
        private void TriggerSave()
        {
            if (OnSave is null)
                return;

            lock (this)
            {
                try
                {
                    OnSave([.. LogsStrings], ImmuableBooks);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Trace save failed: {ex}");
                }
            }
        }

        /// <summary>
        /// Indicates whether a fatal error has occurred.
        /// A fatal error makes any further attempt useless as the error will certainly recur.
        /// </summary>
        public bool HasFatalError()
        {
            int[] codes = [
                SystemCodes.MappingUserDefinedBookStructureMissingChapter,
                SystemCodes.MappingUserDefinedBookStructureMissingSection,
                SystemCodes.InvoiceErrorDetection1
            ];

            lock (Logs)
            {
                TriggerSave();
                return Logs.Any(l => codes.Any(c => c == l.Code));
            }
        }


        /// <summary>
        /// Indicates whether a 'transient' error has occurred.
        /// </summary>
        public bool HasHttpError()
        {
            int[] codes = [
                    OpenAICodes.ClientErrorGettingModels,
                    OpenAICodes.ClientHttpErrorChat,
                    OpenAICodes.ClientHttpErrorAudio,
                    OpenAICodes.ClientHttpErrorDalle,
                    OpenAICodes.ClientErrorChatGpt,
                    OpenAICodes.ClientHttpErrorDalle,
                    OpenAICodes.ClientHttpErrorModeration
            ];

            lock (Logs)
            {
                TriggerSave();
                var errors = Logs.Where(l => codes.Any(c => c == l.Code)).ToList();

                errors.ForEach(e => Console.WriteLine(JsonTool.From(e)));

                return errors.Count > 0;
            }
        }

        public void TraceEvent(Severity severity, int code, string text, string? taskId = null)
        {
            lock (Logs)
            {
                DateTime eventDate = DateTime.Now;

                Logs.Add(new LogEntry() { Code = code, Text = text, Severity = severity, TaskId = taskId });

                AppendToImmuableLogs(severity, code, text, eventDate);

                // We do not log events related to sending trace captures. The LogsStrings traces are
                // ultimately used for displaying to the user in the web page console.
                if (taskId != "T00000")
                    AppendToLogsStrings(severity, code, text, taskId);
            }
        }

        /// <summary>
        /// We create a second LogEntry because this object must be immutable throughout the source code.
        /// This prevents the object from being modified outside of this tracer. We can then, at the end 
        /// of the process, serialize the logs with certainty that they are authentic.
        /// </summary>
        private void AppendToImmuableLogs(Severity severity, int code, string text, DateTime eventDate)
        {
            _immuableLogs.Add(new BookLogEntry()
            {
                DateTime = eventDate,
                Log = new LogEntry() { Code = code, Text = text, Severity = severity }
            });
        }

        private void AppendToLogsStrings(Severity severity, int code, string text, string? taskId)
        {
            string log = $"{DateTime.Now:HH:mm:ss}";

            char s = severity == Severity.Information ? 'I' :
                severity == Severity.Error ? 'E' :
                severity == Severity.Advisor ? 'A' :
                'X';

            log = log + $" {s}{code:00000}";

            string tId = "";
            if (!string.IsNullOrWhiteSpace(taskId))
                tId = $" {taskId}";

            LogsStrings.Add($"{log}{tId} {text}");
        }

        public void TraceBook(Book book)
        {
            Book immuableBook = JsonTool.Clone(book);
            DateTime eventTime = DateTime.Now;

            lock (Logs)
            {
                ImmuableBooks.Add(new()
                {
                    DateTime = eventTime,
                    Book = immuableBook
                });

                TriggerSave();
            }
        }
    }
}
