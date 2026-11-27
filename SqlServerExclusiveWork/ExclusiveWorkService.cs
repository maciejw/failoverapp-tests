using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SqlServerExclusiveWork;

internal sealed class ExclusiveWorkService<TWork>(
    ILogger<ExclusiveWorkService<TWork>> logger,
    IServiceScopeFactory scopeFactory,
    IOptionsMonitor<ExclusiveWorkOptions> optionsMonitor) : BackgroundService where TWork : class, ISqlServerWorkload
{
    private readonly ExclusiveWorkOptions options = optionsMonitor.Get(typeof(TWork).Name);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retry = SqlSessionRetry.Create(logger);
        while (!stoppingToken.IsCancellationRequested)
        {
            await retry.ExecuteAsync(RunLockSessionAsync, stoppingToken);
        }
    }

    private async ValueTask RunLockSessionAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var work = scope.ServiceProvider.GetRequiredService<TWork>();
        var session = await SqlApplicationLockSession.OpenAsync(work.Connection, TWork.WorkName, stoppingToken);

        logger.LogInformation("Waiting for exclusive lock");
        while (!await session.TryAcquireLockAsync(options.LockWaitTimeout, stoppingToken))
        {
            logger.LogInformation("Standby heartbeat: SQL lock wait timed out");
        }

        logger.LogInformation("Acquired exclusive lock");
        await RunActiveAsync(work, stoppingToken);
    }

    private async Task RunActiveAsync(TWork work, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await work.ExecuteAsync(stoppingToken);
            logger.LogInformation("Active heartbeat: batch completed");
            if (options.ReleaseLockAfterEachBatch)
            {
                break;
            }
        }
    }
}
