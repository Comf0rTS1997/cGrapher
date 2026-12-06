using Microsoft.UI.Xaml;

namespace CGrapher.App.Common;

/// <summary>Logs every unhandled exception to the crash log, leaving it unhandled so the crash still surfaces.</summary>
public sealed class CrashLogUnhandledExceptions
{
    private const string SourcePrefix = "Unhandled exception";

    private readonly CrashLog log;

    public CrashLogUnhandledExceptions(CrashLog log)
    {
        this.log = log;
    }

    public void Attach(Application application)
    {
        application.UnhandledException += OnXamlUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    // XAML ends the process with a stowed exception (0xC000027B) right after this handler, so everything known is written now.
    private void OnXamlUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        Write("XAML", $"{e.Message}{Environment.NewLine}{CrashLog.Describe(e.Exception)}");
    }

    private void OnDomainUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        var details = e.ExceptionObject is Exception exception ? CrashLog.Describe(exception) : e.ExceptionObject.ToString();
        Write("AppDomain", $"Terminating: {e.IsTerminating}{Environment.NewLine}{details}");
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Write("Task", CrashLog.Describe(e.Exception));
    }

    private void Write(string source, string? details)
    {
        log.Write($"{SourcePrefix} ({source})", details ?? string.Empty);
    }
}
