using System.Diagnostics;
using System.Globalization;

namespace CGrapher.App.Common;

/// <summary>Opt-in local trace of canvas input for diagnosing input problems: ids, kinds, positions and times, never label text.</summary>
public sealed class AppInputTrace
{
    /// <summary>Setting this environment variable to 1 before the app starts turns the trace on.</summary>
    public const string EnvironmentVariable = "CGRAPHER_TRACE_INPUT";

    private const string EnabledValue = "1";
    private const long MaxFileBytes = 512 * 1024;
    private const string TimestampFormat = "O";
    private const string LogPrefix = "[cGrapher] Input trace:";

    private readonly TimeProvider clock;
    private readonly long startTimestamp;
    private AppInputTraceFile? file;

    /// <summary>Traces into the file, or does nothing when it is null.</summary>
    public AppInputTrace(AppInputTraceFile? file, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        this.file = file;
        this.clock = clock;
        startTimestamp = clock.GetTimestamp();
    }

    public bool IsEnabled => file is not null;

    /// <summary>Traces into %LocalAppData%\cGrapher\logs\input-trace.log when the environment variable asks for it; headless runs never trace.</summary>
    public static AppInputTrace ForCurrentUser(AppInputMode inputMode, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(inputMode);
        var traced = inputMode.IsInteractive && IsRequested(Environment.GetEnvironmentVariable(EnvironmentVariable));
        var file = traced ? new AppInputTraceFile(CrashLogFile.ForCurrentUser().Folder, MaxFileBytes) : null;
        return new AppInputTrace(file, clock);
    }

    public static bool IsRequested(string? value) => string.Equals(value?.Trim(), EnabledValue, StringComparison.Ordinal);

    /// <summary>Appends one line: UTC time, milliseconds since the trace started, the area and the message.</summary>
    public void Write(string area, string message)
    {
        if (file is not { } target)
        {
            return;
        }

        var time = clock.GetUtcNow().ToString(TimestampFormat, CultureInfo.InvariantCulture);
        var elapsed = clock.GetElapsedTime(startTimestamp).TotalMilliseconds;
        try
        {
            target.Append(string.Create(CultureInfo.InvariantCulture, $"{time} +{elapsed:F1}ms {area}: {message}"));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A diagnostic trace must never take the app down, so it stops and says why in the debug output.
            file = null;
            Trace.WriteLine($"{LogPrefix} stopped, could not write '{target.CurrentPath}'. {exception.Message}");
        }
    }
}
