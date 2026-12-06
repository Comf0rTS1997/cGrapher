using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CGrapher.App.Common;

/// <summary>Registers the shared image importer; safe to call from every feature that needs it.</summary>
public static class ImageImportServiceRegistration
{
    public static IServiceCollection AddImageImport(this IServiceCollection services)
    {
        services.TryAddSingleton<ImageImportSvgRasterizer>();
        services.TryAddSingleton<ImageImportService>();
        return services;
    }
}
