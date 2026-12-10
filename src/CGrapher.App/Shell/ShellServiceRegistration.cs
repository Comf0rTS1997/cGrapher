using CGrapher.Core.Editing;
using CGrapher.Core.Export;
using CGrapher.Core.Serialization;
using CGrapher.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CGrapher.App.Shell;

/// <summary>Service registrations for the shell feature and the core editor services every feature shares.</summary>
public static class ShellServiceRegistration
{
    public static IServiceCollection AddShellFeature(this IServiceCollection services, ShellSettingsFile settingsFile)
    {
        services.AddSingleton(settingsFile);
        services.TryAddSingleton<ExportOptionsSerializer>();
        services.AddSingleton<ShellSettingsStore>();
        services.AddSingleton(provider => provider.GetRequiredService<ShellSettingsStore>().Load());
        services.AddSingleton<DiagramFileSerializer>();
        services.AddSingleton<DiagramEditor>();
        services.AddSingleton<CanvasViewState>();

        services.AddSingleton<ShellWindowContext>();
        services.AddSingleton<ShellThemeService>();
        services.AddSingleton<ShellSettingsFontViewModel>();
        services.AddSingleton<ShellSettingsViewModel>();
        services.AddSingleton<ShellAboutViewModel>();
        services.AddSingleton<ShellLicenseViewModel>();

        // The dialog contents are reused for every opening, so their bindings to the singleton view models exist once.
        services.AddSingleton<ShellSettingsDialogContent>();
        services.AddSingleton<ShellAboutDialogContent>();
        services.AddSingleton<ShellLicenseDialogContent>();
        services.AddSingleton<ShellDialogService>();
        services.AddSingleton<ShellFilePicker>();
        services.AddSingleton<ShellDocumentService>();
        services.AddSingleton<ShellDemoMode>();
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<ShellStatusBarViewModel>();
        services.AddSingleton<ShellKeyboardShortcuts>();
        services.AddTransient<ShellCommandBar>();
        services.AddTransient<ShellStatusBar>();
        services.AddSingleton<MainWindow>();
        return services;
    }
}
