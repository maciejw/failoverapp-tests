using FailoverWorker;
using SqlServerExclusiveWork;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.ConfigureOptions<SqlConnectionOptions.ConfigureSqlConnectionString>();
builder.Services.AddExclusiveSqlServerWorkload<DatabaseTimeWork>();

var host = builder.Build();
host.Run();
