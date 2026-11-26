using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SqlServerExclusiveWork;

internal sealed class ExclusiveWorkService<TWork>(
    ILogger<ExclusiveWorkService<TWork>> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService where TWork : class, ISqlServerWorkload
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retry = SqlSessionRetry.Create(logger);
        return retry.ExecuteAsync(RunLockSessionAsync, stoppingToken).AsTask();
    }

    private async ValueTask RunLockSessionAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var work = scope.ServiceProvider.GetRequiredService<TWork>();
        var session = await SqlApplicationLockSession.OpenAsync(work.Connection, TWork.WorkName, stoppingToken);

        logger.LogInformation("Waiting for exclusive lock");
        while (!await session.TryAcquireLockAsync(TimeSpan.FromSeconds(60), stoppingToken))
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
        }
    }
}
