using CGrapher.App.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CGrapher.App.Shell;

/// <summary>Registers the Win32 file dialogs and the cloud-sync notice; safe to call from every feature that needs them.</summary>
public static class ShellFileDialogServiceRegistration
{
    public static IServiceCollection AddShellFileDialogs(this IServiceCollection services)
    {
        services.AddAppNotifications();
        services.TryAddSingleton<ShellFileDialogService>();
        services.TryAddSingleton(_ => ShellFileDialogCloudFolders.FromEnvironment());
        services.TryAddSingleton<ShellFileDialogCloudNotice>();
        return services;
    }
}
