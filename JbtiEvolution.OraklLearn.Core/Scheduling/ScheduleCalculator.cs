using System.Globalization;

namespace JbtiEvolution.OraklLearn.Core.Scheduling
{
    public static class ScheduleCalculator
    {
        public static DateTimeOffset GetNextOccurrenceUtc(JobScheduleOptions schedule, DateTimeOffset nowUtc)
        {
            TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone);

            DateTimeOffset localNow = TimeZoneInfo.ConvertTime(nowUtc, timeZone);

            if (!TimeOnly.TryParse(schedule.Time, CultureInfo.InvariantCulture, out TimeOnly time))
            {
                throw new InvalidOperationException(
                    string.Format(CodeMessages.InvalidScheduleTime, schedule.Time, schedule.Name));
            }

            return schedule.Kind switch
            {
                ScheduleKind.Daily => GetNextDailyUtc(schedule, localNow, nowUtc, time, timeZone),
                ScheduleKind.Weekly => GetNextWeeklyUtc(schedule, localNow, nowUtc, time, timeZone),
                ScheduleKind.Monthly => GetNextMonthlyUtc(schedule, localNow, nowUtc, time, timeZone),
                _ => throw new InvalidOperationException(string.Format(CodeMessages.UnsupportedScheduleKind, schedule.Kind))
            };
        }

        private static DateTimeOffset GetNextDailyUtc(JobScheduleOptions schedule,
            DateTimeOffset localNow, DateTimeOffset nowUtc,
            TimeOnly time, TimeZoneInfo timeZone)
        {
            DateOnly today = DateOnly.FromDateTime(localNow.DateTime);

            for (int i = 0; i < 370; i++)
            {
                DateOnly candidateDate = today.AddDays(i);
                DateTimeOffset candidateUtc = ToUtc(candidateDate, time, timeZone);

                if (candidateUtc > nowUtc)
                    return candidateUtc;
            }

            throw new InvalidOperationException(string.Format(CodeMessages.CalculateNextDailyRunFailed, schedule.Name));
        }

        private static DateTimeOffset GetNextWeeklyUtc(JobScheduleOptions schedule,
            DateTimeOffset localNow, DateTimeOffset nowUtc,
            TimeOnly time, TimeZoneInfo timeZone)
        {
            if (schedule.DaysOfWeek.Count == 0)
            {
                throw new InvalidOperationException(
                    string.Format(CodeMessages.MissingDaysOfWeek, schedule.Name, nameof(schedule.DaysOfWeek)));
            }

            DateOnly today = DateOnly.FromDateTime(localNow.DateTime);

            for (int i = 0; i < 14; i++)
            {
                DateOnly candidateDate = today.AddDays(i);
                DayOfWeek candidateDay = candidateDate.DayOfWeek;

                if (!schedule.DaysOfWeek.Contains(candidateDay))
                    continue;

                DateTimeOffset candidateUtc = ToUtc(candidateDate, time, timeZone);

                if (candidateUtc > nowUtc)
                    return candidateUtc;
            }

            throw new InvalidOperationException(
                string.Format(CodeMessages.CalculateNextWeeklyRunFailed, schedule.Name));
        }

        private static DateTimeOffset GetNextMonthlyUtc(JobScheduleOptions schedule,
            DateTimeOffset localNow, DateTimeOffset nowUtc,
            TimeOnly time, TimeZoneInfo timeZone)
        {
            if (schedule.DayOfMonth is null or < 1 or > 31)
            {
                throw new InvalidOperationException(
                   string.Format(CodeMessages.InvalidDayValue, schedule.Name, nameof(schedule.DayOfMonth)));
            }

            DateOnly currentMonth = new(localNow.Year, localNow.Month, 1);

            for (int i = 0; i < 36; i++)
            {
                DateOnly month = currentMonth.AddMonths(i);

                int daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
                int requestedDay = schedule.DayOfMonth.Value;

                if (requestedDay > daysInMonth && !schedule.UseLastDayIfMonthShorter)
                    continue;

                int actualDay = Math.Min(requestedDay, daysInMonth);

                DateOnly candidateDate = new(month.Year, month.Month, actualDay);
                DateTimeOffset candidateUtc = ToUtc(candidateDate, time, timeZone);

                if (candidateUtc > nowUtc)
                    return candidateUtc;
            }

            throw new InvalidOperationException(
                string.Format(CodeMessages.CalculateNextMonthlyRunFailed, schedule.Name));
        }

        private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo timeZone)
        {
            DateTime localDateTime = date.ToDateTime(time, DateTimeKind.Unspecified);

            // Handles daylight-saving invalid times, for example 02:30 when clocks jump forward.
            while (timeZone.IsInvalidTime(localDateTime))
            {
                localDateTime = localDateTime.AddMinutes(1);
            }

            DateTime utcDateTime = TimeZoneInfo.ConvertTimeToUtc(localDateTime, timeZone);

            return new DateTimeOffset(utcDateTime, TimeSpan.Zero);
        }
    }
}