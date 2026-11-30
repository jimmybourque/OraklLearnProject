using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Core.Scheduling;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public sealed class ScheduledJobsWorker : BackgroundService
{
    private readonly ScheduledJobsOptions _options;
    private readonly IScheduledJobRunner _jobRunner;
    private readonly ILogger<ScheduledJobsWorker> _logger;

    public ScheduledJobsWorker(
        IOptions<ScheduledJobsOptions> options,
        IScheduledJobRunner jobRunner,
        ILogger<ScheduledJobsWorker> logger)
    {
        _options = options.Value;
        _jobRunner = jobRunner;
        _logger = logger;

        Console.WriteLine(_options.ToString());

        _options.Schedules
            .Where(x => x.Enabled)
            .ToList()
            .ForEach(s => CalculateSchedule(s));
    }


    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        WriteOutput(CodeMessages.StartingDataIntegrityWorker);

        List<Task> tasks = [.. _options.Schedules
            .Where(x => x.Enabled)
            .Select(x => RunScheduleLoopAsync(x, stoppingToken))];

        if (tasks.Count == 0)
            WriteOutput(CodeMessages.NoScheduleDefinedForDataIntegrity);

        return Task.WhenAll(tasks);
    }

    private async Task RunScheduleLoopAsync(JobScheduleOptions schedule, CancellationToken stoppingToken)
    {
        WriteOutput(string.Format(CodeMessages.StartingSchedule, schedule.Name));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                DateTimeOffset nextRunUtc = CalculateSchedule(schedule);

                await DelayUntilAsync(nextRunUtc, stoppingToken);

                if (stoppingToken.IsCancellationRequested)
                    break;

                await _jobRunner.RunAsync(schedule.Name, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, string.Format(CodeMessages.RunningScheduleFailed, schedule.Name));
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }

        WriteOutput(string.Format(CodeMessages.StoppedSchedule, schedule.Name));
    }

    private static async Task DelayUntilAsync(DateTimeOffset targetUtc, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TimeSpan delay = targetUtc - DateTimeOffset.UtcNow;

            if (delay <= TimeSpan.Zero)
                return;

            TimeSpan chunk = delay > TimeSpan.FromHours(12) ? TimeSpan.FromHours(12) : delay;

            await Task.Delay(chunk, cancellationToken);
        }
    }

    private static DateTimeOffset CalculateSchedule(JobScheduleOptions schedule)
    {
        DateTimeOffset nextRunUtc = ScheduleCalculator.GetNextOccurrenceUtc(schedule, DateTimeOffset.UtcNow);

        TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone);
        DateTimeOffset localTime = TimeZoneInfo.ConvertTime(nextRunUtc, timeZone);

        string nextTime = $"{localTime:dd MMMM yyyy HH:mm:ss} ({schedule.TimeZone})";
        WriteOutput(string.Format(CodeMessages.ScheduleWithNextRun, schedule, nextTime));

        return nextRunUtc;
    }

    public static void WriteOutput(string text)
    {
        Console.WriteLine($"[{DateTime.Now:dd/MM HH:mm:ss}] {text}");
    }
}
