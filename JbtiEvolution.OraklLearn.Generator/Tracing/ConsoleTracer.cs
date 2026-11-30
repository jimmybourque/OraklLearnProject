using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using static JbtiEvolution.OraklLearn.Generator.Tracing.ConsoleTracer;

namespace JbtiEvolution.OraklLearn.Generator.Tracing
{
    public class ConsoleTracer(VerboseLevels level) : ITracable
    {
        public enum VerboseLevels
        {
            None = 0,
            Information = 1,
            Error = 2
        }

        private readonly VerboseLevels _level = level;

        private bool _hasError = false;
        public bool HasError { get { lock (this) return _hasError; } }

        public void TraceEvent(Severity severity, int code, string text, string? taskId = null)
        {
            if (severity == Severity.Error)
            {
                lock (this)
                    _hasError = true;
            }

            ConsoleColor bck = Console.ForegroundColor;

            try
            {
                lock (this)
                {
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write($"[{DateTime.Now:dd/MM HH:mm:ss}]");

                    if (severity == Severity.Information)
                        Console.ForegroundColor = ConsoleColor.White;
                    else if (severity == Severity.Advisor)
                        Console.ForegroundColor = ConsoleColor.DarkYellow;
                    else if (severity == Severity.Error)
                        Console.ForegroundColor = ConsoleColor.Red;

                    char s = severity == Severity.Information ? 'I' :
                        severity == Severity.Error ? 'E' :
                        severity == Severity.Advisor ? 'A' :
                        'X';

                    Console.Write($" {s}{code:00000}");

                    Console.ForegroundColor = ConsoleColor.White;

                    string tId = "";
                    if (!string.IsNullOrWhiteSpace(taskId))
                        tId = $" {taskId}";

                    Console.WriteLine($"{tId} {text}");
                }
            }
            finally
            {
                Console.ForegroundColor = bck;
            }
        }

        public void TraceBook(Book book)
        {
            TraceEvent(Severity.Information, SystemCodes.ConsoleTracerBookStructureGenerated,
                SystemCodesMessages.ConsoleTracerBookStructureGenerated);
        }

        public void TraceAI(Severity severity, string request, string rawResponse, string? prettyReponse)
        {
            if (_level == VerboseLevels.None)
                return;

            if (!(_level == VerboseLevels.Information && severity == Severity.Information))
                return;

            ConsoleColor bckF = Console.ForegroundColor;
            ConsoleColor bckB = Console.BackgroundColor;

            lock (this)
            {
                try
                {
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.BackgroundColor = ConsoleColor.Red;
                    Console.WriteLine(SystemCodesMessages.ConsoleTracerRequestLabel);

                    Console.ForegroundColor = ConsoleColor.Black;
                    Console.BackgroundColor = ConsoleColor.White;
                    Console.WriteLine(request);

                    Console.ForegroundColor = ConsoleColor.White;
                    Console.BackgroundColor = ConsoleColor.Red;
                    Console.WriteLine(SystemCodesMessages.ConsoleTracerResponseLabel);

                    Console.ForegroundColor = ConsoleColor.Black;
                    Console.BackgroundColor = ConsoleColor.White;
                    Console.WriteLine(prettyReponse);
                }
                finally
                {
                    Console.ForegroundColor = bckF;
                    Console.BackgroundColor = bckB;
                }
            }
        }
    }
}
