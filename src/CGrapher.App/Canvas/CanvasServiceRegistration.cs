using CGrapher.App.Common;
using Microsoft.Extensions.DependencyInjection;

namespace CGrapher.App.Canvas;

/// <summary>Service registrations for the diagram canvas feature.</summary>
public static class CanvasServiceRegistration
{
    public static IServiceCollection AddCanvasFeature(this IServiceCollection services)
    {
        services.AddImageImport();
        services.AddAppTextFont();
        services.AddAppInputTrace();
        services.AddSingleton<CanvasToolboxViewModel>();
        services.AddSingleton<CanvasSystemDoubleClick>();
        services.AddSingleton<CanvasInteractionFactory>();
        services.AddSingleton<CanvasImageDrop>();
        services.AddSingleton<CanvasViewServices>();
        services.AddTransient<CanvasView>();
        return services;
    }
}
