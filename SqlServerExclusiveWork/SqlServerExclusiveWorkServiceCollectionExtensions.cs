using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SqlServerExclusiveWork;

/// <summary>Provides dependency injection registration for exclusive SQL Server workloads.</summary>
public static class SqlServerExclusiveWorkServiceCollectionExtensions
{
    /// <summary>Registers the workload as scoped if needed and adds its exclusive background service.</summary>
    /// <typeparam name="TWork">The concrete workload whose resource name identifies the application lock.</typeparam>
    /// <param name="services">The host's service collection.</param>
    /// <returns>The same service collection for further registration.</returns>
    /// <remarks>The service resolves one workload per session attempt and reuses it across standby waits and active batches.</remarks>
    public static IServiceCollection AddExclusiveSqlServerWorkload<TWork>(this IServiceCollection services)
        where TWork : class, ISqlServerWorkload
    {
        services.TryAddScoped<TWork>();
        return services.AddHostedService<ExclusiveWorkService<TWork>>();
    }
}
