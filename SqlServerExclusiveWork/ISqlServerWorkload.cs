using Microsoft.Data.SqlClient;

namespace SqlServerExclusiveWork;

/// <summary>Defines a unit of work that replicas coordinate through a SQL Server session-owned application lock.</summary>
public interface ISqlServerWorkload
{
    /// <summary>Gets the connection shared by lock acquisition and every protected SQL command.</summary>
    /// <remarks>Supply a closed connection with pooling disabled and a connect retry count of zero.
    /// The service opens it. The workload owns it and must keep the same session open until its scope is disposed.</remarks>
    SqlConnection Connection { get; }

    /// <summary>Executes one batch on <see cref="Connection"/> while the session holds the lock.</summary>
    /// <param name="cancellationToken">Signals that the worker is stopping.</param>
    /// <returns>A task that completes when the batch finishes. Successful completion triggers the active heartbeat.</returns>
    Task ExecuteAsync(CancellationToken cancellationToken);

    /// <summary>Gets the application lock resource name shared by all replicas of this workload.</summary>
    /// <remarks>Use a stable, nonempty name of at most 255 characters. Replicas must use the same database and name to coordinate.</remarks>
    static abstract string WorkName { get; }
}
