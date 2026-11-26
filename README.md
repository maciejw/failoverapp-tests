# SQL Server worker failover

From this directory, start SQL Server and both .NET 10 workers with your default Compose provider:

```powershell
podman compose up -d --build
podman compose logs -f worker
```

Compose reads the Git-ignored `.local/sql.env`. On a fresh checkout, create it with the following entries and substitute a strong password:

```dotenv
MSSQL_SA_PASSWORD='your-password'
ConnectionStringsOverride__Database__Password=${MSSQL_SA_PASSWORD}
```

SQL Server uses the first entry. Compose expands the second for the worker. For each named SQL connection, the worker loads `ConnectionStrings:<name>` into a `SqlConnectionStringBuilder` and binds `ConnectionStringsOverride:<name>` onto it. For example, `ConnectionStringsOverride__Database__Password` sets the password for `Database`.

Both workers request the same exclusive session-owned application lock in `tempdb`. Each replica opens one non-pooled SQL connection per acquisition attempt. The scoped workload owns that connection. After acquiring the lock, the workload executes every batch on that same open session. If the session disconnects, the worker abandons the attempt and must acquire the lock again on a fresh session. After each 60-second SQL lock timeout, the standby logs a heartbeat and immediately waits again on the same session. The active worker logs its heartbeat after each successful query.

On a transient SQL failure, Polly retries the entire session with exponential backoff and jitter. The base delay is two seconds and the maximum is 30 seconds. Each attempt opens a fresh connection and acquires the lock before running work. Retry counts span the worker lifetime. A normal standby timeout stays within the same attempt.

To try failover, identify the worker logging database times and kill that container. For example, if worker 2 owns the lock:

```powershell
podman kill failoverapp-tests-worker-2
podman logs --since 10s failoverapp-tests-worker-1
podman start failoverapp-tests-worker-2
```

SQL Server releases the lock when it detects that the owning session has disconnected. The waiting request can then acquire the lock. The restarted replica returns as standby.

Stop and remove the demo containers with `podman compose down`.
