using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using SqlServerExclusiveWork;

namespace FailoverWorker;

/// <summary>Simulates a one-second batch and logs the SQL Server time returned by the query.</summary>
/// <param name="connectionStrings">Provides the named <c>Database</c> connection settings.</param>
/// <param name="logger">Receives the database timestamp after each successful batch.</param>
public sealed class DatabaseTimeWork(
    IOptionsMonitor<SqlConnectionOptions> connectionStrings,
    ILogger<DatabaseTimeWork> logger) : ISqlServerWorkload, IAsyncDisposable
{
    /// <inheritdoc/>
    public SqlConnection Connection { get; } = new(connectionStrings.Get("Database").ConnectionString);

    /// <inheritdoc/>
    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = "WAITFOR DELAY '00:00:01'; SELECT GETDATE();";
        var date = (DateTime)(await command.ExecuteScalarAsync(cancellationToken))!;
        logger.LogInformation("Database time: {DatabaseTime:yyyy-MM-dd HH:mm:ss.fff}", date);
    }

    /// <summary>Disposes the workload's SQL connection, ending its session.</summary>
    /// <returns>A task that completes when the connection has been disposed.</returns>
    public ValueTask DisposeAsync() => Connection.DisposeAsync();

    /// <inheritdoc/>
    public static string WorkName => nameof(DatabaseTimeWork);
}
