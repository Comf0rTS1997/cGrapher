using CGrapher.App.Common;
using Microsoft.Extensions.DependencyInjection;

namespace CGrapher.App.Properties;

/// <summary>Service registrations for the properties pane feature.</summary>
public static class PropertiesServiceRegistration
{
    /// <summary>Registers the pane, its view models and the image importer; DiagramEditor and EditorSettings come from the shell feature.</summary>
    public static IServiceCollection AddPropertiesFeature(this IServiceCollection services)
    {
        services.AddImageImport();
        services.AddSingleton<PropertiesText>();
        services.AddSingleton<PropertiesCanvasViewModel>();
        services.AddSingleton<PropertiesShapeViewModel>();
        services.AddSingleton<PropertiesSectionViewModel>();
        services.AddSingleton<PropertiesWireViewModel>();
        services.AddSingleton<PropertiesMultipleViewModel>();
        services.AddSingleton<PropertiesViewModel>();
        services.AddTransient<PropertiesPane>();
        return services;
    }
}
