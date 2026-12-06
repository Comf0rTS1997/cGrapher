using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CGrapher.App.Common;

/// <summary>Registers the shared text font; safe to call from every feature that draws diagram text.</summary>
public static class AppTextFontServiceRegistration
{
    public static IServiceCollection AddAppTextFont(this IServiceCollection services)
    {
        services.TryAddSingleton<AppTextFont>();
        return services;
    }
}
