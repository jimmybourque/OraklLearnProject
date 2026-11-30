using System.Globalization;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace JbtiEvolution.OraklLearn.Core.Scheduling
{
    public sealed class ScheduledJobsOptions : IValidatableObject
    {
        public List<JobScheduleOptions> Schedules { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            foreach (IGrouping<string, JobScheduleOptions> group in Schedules
                .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(x => x.Count() > 1))
            {
                string[] duplicatePaths = [.. Schedules
                    .Select((schedule, index) => new { schedule, index })
                    .Where(x => string.Equals(x.schedule.Name?.Trim(), group.Key, StringComparison.OrdinalIgnoreCase))
                    .Select(x => $"{nameof(Schedules)}[{x.index}].{nameof(JobScheduleOptions.Name)}")];

                yield return new ValidationResult(string.Format(CodeMessages.ScheduleConflictName, group.Key), duplicatePaths);
            }
        }
    }

    public sealed class JobScheduleOptions
    {
        public string Name { get; set; } = string.Empty;

        public bool Enabled { get; set; } = true;

        public ScheduleKind Kind { get; set; }

        public string Time { get; set; }// "00:00:00"

        /// <summary>
        /// Time zone identifier, for example UTC, America/Montreal, or Europe/Paris.
        /// </summary>
        public string TimeZone { get; set; }

        public List<DayOfWeek> DaysOfWeek { get; set; } = [];

        public int? DayOfMonth { get; set; }

        public bool UseLastDayIfMonthShorter { get; set; } = true;

        public override string ToString()
        {
            return ToDisplayString(CultureInfo.CurrentUICulture);
        }

        public string ToDisplayString(CultureInfo? culture = null)
        {
            if (!Enabled)
                return string.Format(culture, CodeMessages.ScheduleLabel_ScheduleDisabled, Name);

            return Kind switch
            {
                ScheduleKind.Daily => BuildDailyDescription(),
                ScheduleKind.Weekly => BuildWeeklyDescription(),
                ScheduleKind.Monthly => BuildMonthlyDescription(),
                _ => string.Format(culture, CodeMessages.ScheduleLabel_UnknownRecurrenceKind, Name)
            };
        }

        private string BuildDailyDescription()
        {
            return string.Format(CodeMessages.ScheduleLabel_DailyDescription, Name, Time, TimeZone);
        }

        private string BuildWeeklyDescription()
        {
            if (DaysOfWeek.Count == 0)
                return string.Format(CodeMessages.ScheduleLabel_WeeklyNoDaysConfigured, Name, Time, TimeZone);

            string fmtDays = FormatDayList(DaysOfWeek);
            return string.Format(CodeMessages.ScheduleLabel_WeeklyDescription, Name, fmtDays, Time, TimeZone);
        }

        private string BuildMonthlyDescription()
        {
            if (DayOfMonth is null)
            {
                return string.Format(CodeMessages.ScheduleLabel_MonthlyNoDayConfigured,
                    Name, Time, TimeZone);
            }

            string text = string.Format(CodeMessages.ScheduleLabel_MonthlyDescription,
                Name, FormatOrdinalDay(DayOfMonth.Value), Time, TimeZone);

            if (!UseLastDayIfMonthShorter)
                return text + ".";

            return string.Format(CodeMessages.ScheduleLabel_MonthlyWithFallback, text);
        }

        private static string FormatDayList(IEnumerable<DayOfWeek> daysOfWeek)
        {
            List<string> dayNames = [.. daysOfWeek
                .Distinct()
                .OrderBy(GetDayOrder)
                .Select(day => Thread.CurrentThread.CurrentCulture.DateTimeFormat.GetDayName(day))];

            return JoinNaturalLanguage(dayNames);
        }

        private static int GetDayOrder(DayOfWeek dayOfWeek) => dayOfWeek == DayOfWeek.Sunday ? 7 : (int)dayOfWeek;

        private static string JoinNaturalLanguage(IReadOnlyList<string> values) => values.Count switch
        {
            0 => string.Empty,
            1 => values[0],
            2 => string.Concat(values[0], values[1]),
            _ => JoinMultipleValues(values)
        };

        private static string JoinMultipleValues(IReadOnlyList<string> values)
        {
            StringBuilder builder = new();
            bool useOxfordComma = Thread.CurrentThread.CurrentCulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);

            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0)
                {
                    if (i == values.Count - 1)
                        builder.Append(useOxfordComma ? "," : string.Empty).Append($" {CodeMessages.ScheduleLabel_And} ");
                    else
                        builder.Append(", ");
                }

                builder.Append(values[i]);
            }

            return builder.ToString();
        }

        private static string FormatOrdinalDay(int dayOfMonth)
        {
            return dayOfMonth == 1
            ? $"{dayOfMonth}{CodeMessages.ScheduleLabel_FirstDay.Replace("_", "")}"
            : $"{dayOfMonth}{CodeMessages.ScheduleLabel_NextDay.Replace("_", "")}";
        }
    }

    public enum ScheduleKind
    {
        Unknown,
        Daily,
        Weekly,
        Monthly
    }
}
