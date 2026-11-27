using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace SqlServerExclusiveWork;

/// <summary>Provides dependency injection registration for exclusive SQL Server workloads.</summary>
public static class SqlServerExclusiveWorkServiceCollectionExtensions
{
    /// <summary>Registers the workload as scoped if needed and adds its exclusive background service.</summary>
    /// <typeparam name="TWork">The concrete workload whose resource name identifies the application lock.</typeparam>
    /// <param name="services">The host's service collection.</param>
    /// <returns>The same service collection for further registration.</returns>
    /// <remarks>Binds options from ExclusiveWork:&lt;workload type name&gt; in the host configuration.</remarks>
    public static IServiceCollection AddExclusiveSqlServerWorkload<TWork>(this IServiceCollection services)
        where TWork : class, ISqlServerWorkload
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<ExclusiveWorkOptions>, ConfigureExclusiveWorkOptions>());
        services.AddOptions<ExclusiveWorkOptions>(typeof(TWork).Name)
            .Validate(o => o.LockWaitTimeout > TimeSpan.Zero && o.LockWaitTimeout.TotalMilliseconds <= int.MaxValue,
                "LockWaitTimeout must be positive and fit in a SQL Server integer in milliseconds.")
            .ValidateOnStart();
        services.TryAddScoped<TWork>();
        return services.AddHostedService<ExclusiveWorkService<TWork>>();
    }
}
