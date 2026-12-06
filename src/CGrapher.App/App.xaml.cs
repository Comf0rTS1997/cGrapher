using CGrapher.App.Canvas;
using CGrapher.App.Common;
using CGrapher.App.Export;
using CGrapher.App.Properties;
using CGrapher.App.Shell;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace CGrapher.App;

/// <summary>Composition root: builds the service provider and opens the main window.</summary>
public partial class App : Application
{
    private readonly ShellSnapshotRequest? snapshotRequest;
    private readonly bool benchmarkRequested;
    private readonly IServiceProvider services;

    public App()
    {
        var commandLine = Environment.GetCommandLineArgs();
        snapshotRequest = ShellSnapshotRequest.Parse(commandLine);
        benchmarkRequested = ShellBenchmarkMode.IsRequested(commandLine);

        // Right after parsing, which picks the log folder, so that even a crash during startup is logged locally.
        var crashLog = CrashLogFor(commandLine, snapshotRequest);
        if (snapshotRequest is null && !benchmarkRequested)
        {
            // Headless runs write only the paths they are given, so only an interactive start records the exclusion.
            new CrashLogErrorReportingExclusion(crashLog).Register();
        }

        new CrashLogUnhandledExceptions(crashLog).Attach(this);

        if (snapshotRequest?.Theme is ApplicationTheme theme)
        {
            RequestedTheme = theme;
        }

        InitializeComponent();
        services = BuildServices(snapshotRequest, benchmarkRequested);
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        if (benchmarkRequested)
        {
            services.GetRequiredService<ShellBenchmarkMode>().Start(Environment.GetCommandLineArgs());
            return;
        }

        var window = services.GetRequiredService<MainWindow>();
        if (snapshotRequest is null)
        {
            window.Activate();
            return;
        }

        services.GetRequiredService<ShellSnapshotMode>().Start();
    }

    // Headless runs never write the user's own crash log: they log to their --log-dir, else to standard error only.
    private static CrashLog CrashLogFor(IReadOnlyList<string> commandLine, ShellSnapshotRequest? snapshotRequest)
    {
        if (snapshotRequest is not null)
        {
            return CrashLogIn(snapshotRequest.LogFolder);
        }

        if (ShellBenchmarkMode.IsRequested(commandLine))
        {
            return CrashLogIn(ShellBenchmarkMode.LogFolder(commandLine));
        }

        return new CrashLog(CrashLogFile.ForCurrentUser());
    }

    private static CrashLog CrashLogIn(string? folder)
    {
        return folder is null ? CrashLog.WithoutFile() : new CrashLog(CrashLogFile.ForFolder(folder));
    }

    private static ServiceProvider BuildServices(ShellSnapshotRequest? snapshotRequest, bool benchmarkRequested)
    {
        var services = new ServiceCollection();
        services.AddSingleton(new AppInputMode(snapshotRequest is null));
        services.AddCommonServices();
        services.AddShellFeature(SettingsFileFor(snapshotRequest, benchmarkRequested));
        services.AddShellFileDialogs();
        services.AddAppTextFont();
        services.AddAppNotifications();
        services.AddPropertiesFeature();
        services.AddCanvasFeature();
        services.AddExportFeature();
        if (snapshotRequest is not null)
        {
            services.AddSingleton(snapshotRequest);
            services.AddSingleton<ShellSnapshotExport>();
            services.AddSingleton<ShellSnapshotMode>();
        }

        if (benchmarkRequested)
        {
            services.AddSingleton<ShellBenchmarkMode>();
        }

        return services.BuildServiceProvider();
    }

    // Headless runs never touch the user's settings: snapshots use --settings or keep settings in memory, and benchmarks keep them in memory.
    private static ShellSettingsFile SettingsFileFor(ShellSnapshotRequest? snapshotRequest, bool benchmarkRequested)
    {
        if (benchmarkRequested)
        {
            return new ShellSettingsFile(null);
        }

        return snapshotRequest is null ? ShellSettingsFile.ForCurrentUser() : new ShellSettingsFile(snapshotRequest.SettingsPath);
    }
}
