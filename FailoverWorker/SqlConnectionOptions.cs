using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace FailoverWorker;


/// <summary>Contains the effective connection string for a named SQL Server connection.</summary>
public sealed class SqlConnectionOptions
{
    /// <summary>Gets or sets the connection string after named overrides have been applied. It may contain credentials.</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Builds named options from <c>ConnectionStrings</c> and <c>ConnectionStringsOverride</c>.</summary>
    /// <param name="configuration">The configuration containing the base connection strings and their overrides.</param>
    public sealed class ConfigureSqlConnectionString(IConfiguration configuration)
        : IConfigureNamedOptions<SqlConnectionOptions>
    {
        /// <summary>Applies the named base connection string followed by its builder property overrides.</summary>
        /// <param name="name">The connection name. A null or empty name skips configuration.</param>
        /// <param name="options">The options that receive the resulting connection string.</param>
        /// <exception cref="InvalidOperationException">The named base connection string is missing.</exception>
        public void Configure(string? name, SqlConnectionOptions options)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            var connectionString = configuration.GetConnectionString(name)
                ?? throw new InvalidOperationException($"Missing connection string '{name}'.");
            var builder = new SqlConnectionStringBuilder(connectionString);
            configuration.GetSection($"ConnectionStringsOverride:{name}").Bind(builder);
            options.ConnectionString = builder.ConnectionString;
        }

        /// <summary>Handles the unnamed options instance, which has no configured connection.</summary>
        /// <param name="options">The default options instance.</param>
        public void Configure(SqlConnectionOptions options) => Configure(Options.DefaultName, options);
    }


}
