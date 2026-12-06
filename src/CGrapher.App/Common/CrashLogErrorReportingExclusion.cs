using System.Reflection;
using Windows.Win32;

namespace CGrapher.App.Common;

/// <summary>Excludes the app from Windows Error Reporting for the current user, so crash reports and dumps are never uploaded.</summary>
public sealed class CrashLogErrorReportingExclusion
{
    private const string LogSource = "Error reporting";
    private const string ExecutableExtension = ".exe";

    private readonly CrashLog log;

    public CrashLogErrorReportingExclusion(CrashLog log)
    {
        this.log = log;
    }

    /// <summary>Registers the exclusion; a failure goes to the crash log because the app still works without it.</summary>
    public void Register()
    {
        if (OwnExecutableName() is not { } executableName)
        {
            log.Write(LogSource, $"Not excluded from Windows Error Reporting: the process '{Environment.ProcessPath}' is not the app's own executable.");
            return;
        }

        // The bare file name covers every copy of the app, such as a build output and a published folder.
        var result = PInvoke.WerAddExcludedApplication(executableName, false);
        if (result.Failed)
        {
            log.Write(LogSource, $"Could not exclude '{executableName}' from Windows Error Reporting (HRESULT {result}).");
        }
    }

    // Under a shared host such as dotnet.exe the exclusion would silence every app it runs, so only the app's own executable qualifies.
    private static string? OwnExecutableName()
    {
        var processName = Path.GetFileName(Environment.ProcessPath);
        var expectedName = Assembly.GetEntryAssembly()?.GetName().Name + ExecutableExtension;
        return string.Equals(processName, expectedName, StringComparison.OrdinalIgnoreCase) ? processName : null;
    }
}
