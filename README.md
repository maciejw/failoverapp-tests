# SQL Server worker failover

From this directory, start SQL Server and both .NET 10 workers with your default Compose provider:

```powershell
podman compose up -d --build
podman compose logs -f worker
```

The worker image restores packages from nuget.org by default. To choose a different feed, set `NUGET_SOURCE` in the Git-ignored `.env` next to `compose.yaml`. Compose passes the URL to the worker image build.

```dotenv
NUGET_SOURCE=https://api.nuget.org/v3/index.json
```

Compose reads SQL settings from the Git-ignored `.local/sql.env`. On a fresh checkout, create it with the following entries and substitute a strong password:

```dotenv
MSSQL_SA_PASSWORD='your-password'
ConnectionStringsOverride__Database__Password=${MSSQL_SA_PASSWORD}
```

SQL Server uses the first entry. Compose expands the second for the worker. For each named SQL connection, the worker loads `ConnectionStrings:<name>` into a `SqlConnectionStringBuilder` and binds `ConnectionStringsOverride:<name>` onto it. For example, `ConnectionStringsOverride__Database__Password` sets the password for `Database`.

Both workers request the same exclusive session-owned application lock in `tempdb`. Each replica opens one non-pooled SQL connection per acquisition attempt. The scoped workload owns that connection. After acquiring the lock, the workload executes every batch on that same open session. If the session disconnects, the worker abandons the attempt and must acquire the lock again on a fresh session. After each 60-second SQL lock timeout, the standby logs a heartbeat and immediately waits again on the same session. The active worker logs its heartbeat after each successful query.

By default the active worker keeps the lock across batches. To let both replicas compete after each batch, set `$env:ExclusiveWork__DatabaseTimeWork__ReleaseLockAfterEachBatch = 'true'` in PowerShell before running Compose. In this mode each successful batch ends its session and the worker opens a fresh connection to acquire the lock again. The lock covers the entire batch. Either replica can win consecutive batches.

Each workload uses named `ExclusiveWorkOptions` keyed by its concrete type name. For example, `DatabaseTimeWork` reads the `ExclusiveWork:DatabaseTimeWork` section of `FailoverWorker/appsettings.json` at startup. Set `$env:ExclusiveWork__DatabaseTimeWork__LockWaitTimeout = '00:00:10'` before starting Compose for a ten-second standby heartbeat. To override a setting in code after workload registration, use `services.Configure<ExclusiveWorkOptions>(nameof(DatabaseTimeWork), options => options.ReleaseLockAfterEachBatch = true)`.

On a transient SQL failure, Polly retries the entire session with exponential backoff and jitter. The base delay is two seconds and the maximum is 30 seconds. Each attempt opens a fresh connection and acquires the lock before running work. In per-batch mode the retry count resets after each successful batch. A normal standby timeout stays within the same attempt.

To try failover in the default mode, identify the worker logging database times and kill that container. For example, if worker 2 owns the lock:

```powershell
podman kill failoverapp-tests-worker-2
podman logs --since 10s failoverapp-tests-worker-1
podman start failoverapp-tests-worker-2
```

SQL Server releases the lock when it detects that the owning session has disconnected. The waiting request can then acquire the lock. The restarted replica returns as standby.

Stop and remove the demo containers with `podman compose down`.
