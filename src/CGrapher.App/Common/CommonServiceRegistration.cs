using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Windows.ApplicationModel.Resources;

namespace CGrapher.App.Common;

/// <summary>Registers the services every feature shares: strings, pending-edit coordination, the high contrast state and the font list.</summary>
public static class CommonServiceRegistration
{
    public static IServiceCollection AddCommonServices(this IServiceCollection services)
    {
        // MRT Core finds the app's .pri file next to the executable, which also works unpackaged.
        services.TryAddSingleton(_ => new ResourceLoader());
        services.TryAddSingleton<AppStrings>();
        services.TryAddSingleton<PendingEditCoordinator>();
        services.TryAddSingleton<HighContrastMonitor>();
        services.TryAddSingleton(_ => new AppFontCatalog(AppFontCatalogSystemFamilies.Read));
        return services;
    }
}
