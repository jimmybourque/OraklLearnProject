namespace JbtiEvolution.OraklLearn.Core.Scheduling
{
    public interface IScheduledJobRunner
    {
        Task RunAsync(string scheduleName, CancellationToken cancellationToken);
    }
}