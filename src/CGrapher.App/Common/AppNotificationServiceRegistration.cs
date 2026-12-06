using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CGrapher.App.Common;

/// <summary>Registers the shared notification service and its bar; safe to call from every feature that reports to the user.</summary>
public static class AppNotificationServiceRegistration
{
    public static IServiceCollection AddAppNotifications(this IServiceCollection services)
    {
        services.TryAddSingleton<AppNotificationService>();
        services.TryAddSingleton<AppNotificationBar>();
        return services;
    }
}
