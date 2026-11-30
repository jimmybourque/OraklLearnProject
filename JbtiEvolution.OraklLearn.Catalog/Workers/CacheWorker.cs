using JbtiEvolution.OraklLearn.Catalog.Processors;

namespace JbtiEvolution.OraklLearn.Catalog.Workers
{
    public class CacheWorker(BookCacheProcessor bookCache, ExamCacheProcessor examCache) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("[WORKER] Book Cache Starting");
            await bookCache.StartAsync(stoppingToken);

            Console.WriteLine("[WORKER] Exam Cache Starting");
            await examCache.StartAsync(stoppingToken);

            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("[WORKER] Book Cache Stopping");
            await bookCache.StopAsync(cancellationToken);

            Console.WriteLine("[WORKER] Exam Cache Stopping");
            await examCache.StopAsync(cancellationToken);

            await base.StopAsync(cancellationToken);
        }
    }
}
