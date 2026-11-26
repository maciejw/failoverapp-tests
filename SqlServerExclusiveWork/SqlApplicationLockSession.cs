using Microsoft.Data.SqlClient;

using System.Data;

namespace SqlServerExclusiveWork;

internal sealed class SqlApplicationLockSession
{
    private readonly SqlConnection connection;
    private readonly string resource;

    private SqlApplicationLockSession(SqlConnection connection, string resource)
    {
        this.connection = connection;
        this.resource = resource;
    }

    /// <summary>Validates and opens the workload-owned connection for session lock requests.</summary>
    /// <param name="connection">A closed connection with pooling and connection recovery disabled.</param>
    /// <param name="resource">The application lock name.</param>
    /// <param name="cancellationToken">Cancels the connection attempt.</param>
    /// <returns>A lock session borrowing the open connection.</returns>
    public static async Task<SqlApplicationLockSession> OpenAsync(
        SqlConnection connection, string resource, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(resource);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(resource.Length, 255);

        var settings = new SqlConnectionStringBuilder(connection.ConnectionString);
        if (settings.Pooling || settings.ConnectRetryCount != 0)
        {
            throw new ArgumentException("A session-owned application lock requires Pooling=False and ConnectRetryCount=0.", nameof(connection));
        }

        await connection.OpenAsync(cancellationToken);
        return new SqlApplicationLockSession(connection, resource);
    }

    /// <summary>Waits for SQL Server to grant an exclusive application lock to this session.</summary>
    /// <param name="timeout">The maximum SQL lock wait. Zero requests immediate acquisition.</param>
    /// <param name="cancellationToken">Cancels the pending command.</param>
    /// <returns>True when the lock is acquired, or false when the SQL lock wait times out.</returns>
    public async Task<bool> TryAcquireLockAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout, TimeSpan.Zero);
        using var command = connection.CreateCommand();
        command.CommandTimeout = 0;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "sys.sp_getapplock";
        command.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = resource;
        command.Parameters.Add("@LockMode", SqlDbType.VarChar, 32).Value = "Exclusive";
        command.Parameters.Add("@LockOwner", SqlDbType.VarChar, 32).Value = "Session";
        command.Parameters.Add("@LockTimeout", SqlDbType.Int).Value = checked((int)Math.Ceiling(timeout.TotalMilliseconds));
        var result = command.Parameters.Add("@RETURN_VALUE", SqlDbType.Int);
        result.Direction = ParameterDirection.ReturnValue;

        await command.ExecuteNonQueryAsync(cancellationToken);
        return (int)result.Value switch
        {
            0 or 1 => true,
            -1 => false,
            -2 when cancellationToken.IsCancellationRequested => throw new OperationCanceledException(cancellationToken),
            -2 => throw new InvalidOperationException($"SQL Server canceled the lock request for '{resource}' (sp_getapplock returned -2)."),
            -3 => throw new ApplicationLockDeadlockException(resource),
            var code => throw new InvalidOperationException($"sp_getapplock returned {code} for '{resource}'.")
        };
    }

}

internal sealed class ApplicationLockDeadlockException(string resource)
    : Exception($"The lock request for '{resource}' was a deadlock victim (sp_getapplock returned -3).");
