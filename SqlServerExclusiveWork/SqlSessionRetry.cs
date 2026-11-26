using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using Polly;
using Polly.Retry;

namespace SqlServerExclusiveWork;

internal static class SqlSessionRetry
{
    /// <summary>Creates the retry policy for a complete SQL lock session attempt.</summary>
    /// <param name="logger">Receives the cause and delay of each retry.</param>
    /// <returns>A pipeline that retries transient session failures with capped exponential backoff and jitter.</returns>
    public static ResiliencePipeline Create(ILogger logger) =>
        new ResiliencePipelineBuilder().AddRetry(new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder()
                .Handle<SqlException>(IsTransient)
                .Handle<ApplicationLockDeadlockException>(),
            Delay = TimeSpan.FromSeconds(2),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            MaxDelay = TimeSpan.FromSeconds(30),
            MaxRetryAttempts = int.MaxValue,
            OnRetry = args =>
            {
                logger.LogWarning(args.Outcome.Exception, "SQL session retry {Attempt} in {Delay}",
                    args.AttemptNumber + 1, args.RetryDelay);
                return default;
            }
        }).Build();

    private static bool IsTransient(SqlException exception)
    {
        foreach (SqlError error in exception.Errors)
        {
            if (error.Number is -2 or 1205 or 1222 // Command timeout, deadlock, lock timeout
                or 64 or 233 or 596 or 10053 or 10054 or 10060 or 10061 // Lost or refused connection
                || (error.Number == 0 && error.Class >= 20)) // SqlClient transport failure
            {
                return true;
            }
        }
        return false;
    }
}
