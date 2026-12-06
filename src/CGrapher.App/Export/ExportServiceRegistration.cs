using CGrapher.App.Common;
using CGrapher.App.Shell;
using CGrapher.Core.Export;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CGrapher.App.Export;

/// <summary>Service registrations for the export feature: scene building, the file writers and the export dialog.</summary>
public static class ExportServiceRegistration
{
    public static IServiceCollection AddExportFeature(this IServiceCollection services)
    {
        services.AddAppTextFont();
        services.AddAppNotifications();
        services.AddShellFileDialogs();
        services.TryAddSingleton<ExportOptionsSerializer>();
        services.AddSingleton(provider => provider.GetRequiredService<ShellSettingsStore>().LoadExportPreferences());
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(_ => new ExportPdfFonts(Environment.GetFolderPath(Environment.SpecialFolder.Fonts)));

        services.AddSingleton<ExportWin2DFonts>();
        services.AddSingleton<IExportTextLayout, ExportWin2DTextLayout>();
        services.AddSingleton<IExportGlyphOutlines, ExportWin2DGlyphOutlines>();
        services.AddSingleton<ExportSceneBuilder>();
        services.AddSingleton<ExportWin2DRenderer>();
        services.AddSingleton<ExportRasterWriter>();
        services.AddSingleton<ExportSvgWriter>();
        services.AddSingleton<ExportPdfImages>();
        services.AddSingleton<ExportPdfWriter>();
        services.AddSingleton<ExportActivity>();
        services.AddSingleton<ExportService>();

        services.AddSingleton<ExportFilePicker>();
        services.AddSingleton<ExportPreviewRenderer>();
        services.AddSingleton<ExportProblemText>();
        services.AddSingleton<ExportDialogViewModel>();

        // One content lives for the whole app, like the settings dialog's, so its bindings exist once.
        services.AddSingleton<ExportDialogContent>();
        services.AddSingleton<ExportDialogService>();
        return services;
    }
}
