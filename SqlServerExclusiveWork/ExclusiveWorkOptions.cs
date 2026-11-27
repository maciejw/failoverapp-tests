using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace SqlServerExclusiveWork;

/// <summary>Controls lock acquisition and ownership for a registered workload.</summary>
public sealed class ExclusiveWorkOptions
{
    /// <summary>How long SQL Server waits for the lock before the standby logs and waits again.</summary>
    public TimeSpan LockWaitTimeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>Whether to release the session lock and compete again after each successful batch.</summary>
    public bool ReleaseLockAfterEachBatch { get; set; }
}

internal sealed class ConfigureExclusiveWorkOptions(IConfiguration configuration) : IConfigureNamedOptions<ExclusiveWorkOptions>
{
    public void Configure(string? name, ExclusiveWorkOptions options)
    {
        if (!string.IsNullOrEmpty(name))
        {
            configuration.GetSection($"ExclusiveWork:{name}").Bind(options);
        }
    }

    public void Configure(ExclusiveWorkOptions options) => Configure(Options.DefaultName, options);
}
