using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CGrapher.App.Common;

/// <summary>Registers the opt-in input trace; needs the app's AppInputMode registered.</summary>
public static class AppInputTraceServiceRegistration
{
    public static IServiceCollection AddAppInputTrace(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(provider => AppInputTrace.ForCurrentUser(provider.GetRequiredService<AppInputMode>(), provider.GetRequiredService<TimeProvider>()));
        return services;
    }
}
