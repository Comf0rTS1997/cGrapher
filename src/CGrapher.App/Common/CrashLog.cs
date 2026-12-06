using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace CGrapher.App.Common;

/// <summary>Records crashes and error-reporting problems in the local crash log, the debug trace and standard error, never anywhere else.</summary>
public sealed class CrashLog
{
    private const string LogPrefix = "[cGrapher]";
    private const string TimestampFormat = "O";
    private const int MaxChainLength = 32;

    private readonly CrashLogFile? file;

    public CrashLog(CrashLogFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        this.file = file;
    }

    private CrashLog()
    {
        file = null;
    }

    /// <summary>A log that only reaches the debug trace and standard error, for headless runs given no folder to write to.</summary>
    public static CrashLog WithoutFile()
    {
        return new CrashLog();
    }

    /// <summary>Writes the entry synchronously, so it is on disk even when the process is torn down right after.</summary>
    public void Write(string source, string details)
    {
        WriteToTraceAndConsole($"{LogPrefix} {source}: {details}");
        if (file is null)
        {
            return;
        }

        var timestamp = DateTimeOffset.UtcNow.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        try
        {
            file.Append($"{timestamp} {source}: {details}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Throwing from a crash handler would hide the original failure, so the log failure is reported beside it.
            WriteToTraceAndConsole($"{LogPrefix} Could not write '{file.CurrentPath}'. {exception.Message}");
        }
    }

    /// <summary>Formats the exception with the HRESULT of every exception in its chain, its WinRT error text and its full stack traces.</summary>
    public static string Describe(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var text = new StringBuilder();
        foreach (var current in Chain(exception))
        {
            text.Append(CultureInfo.InvariantCulture, $"{current.GetType().FullName} (HRESULT 0x{current.HResult:X8}): {current.Message}");
            text.AppendLine();
            foreach (var entry in current.Data.Cast<DictionaryEntry>().Where(entry => entry.Value is string))
            {
                text.Append(CultureInfo.InvariantCulture, $"  {entry.Key}: {entry.Value}");
                text.AppendLine();
            }
        }

        text.Append(exception);
        return text.ToString();
    }

    // Breadth-first over inner exceptions, bounded so a cyclic or huge chain cannot stall the crash handler.
    private static IEnumerable<Exception> Chain(Exception exception)
    {
        var pending = new Queue<Exception>();
        pending.Enqueue(exception);
        for (var count = 0; count < MaxChainLength && pending.TryDequeue(out var current); count++)
        {
            yield return current;
            if (current is AggregateException aggregate)
            {
                foreach (var next in aggregate.InnerExceptions)
                {
                    pending.Enqueue(next);
                }
            }
            else if (current.InnerException is { } inner)
            {
                pending.Enqueue(inner);
            }
        }
    }

    private static void WriteToTraceAndConsole(string message)
    {
        Trace.WriteLine(message);
        Console.Error.WriteLine(message);
        Console.Error.Flush();
    }
}
