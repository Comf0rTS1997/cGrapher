using System.Diagnostics;
using System.Globalization;
using System.Text;
using CGrapher.App.Canvas;
using CGrapher.App.Common;
using CGrapher.Core.Editing;
using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace CGrapher.App.Shell;

/// <summary>`--benchmark` command line: times canvas frames of a diagram offscreen and exits; no window is created, so none can activate or take input.</summary>
public sealed class ShellBenchmarkMode
{
    public const string Usage = "Usage: CGrapher.App.exe --benchmark <file.cgraph> [--frames N] [--size <W>x<H>] [--dpi N] [--theme light|dark] [--tag text] [--out <report.md>] [--capture <png path prefix>] [--log-dir <folder>]";

    private const string BenchmarkSwitch = "--benchmark";
    private const string FramesSwitch = "--frames";
    private const string SizeSwitch = "--size";
    private const string DpiSwitch = "--dpi";
    private const string ThemeSwitch = "--theme";
    private const string TagSwitch = "--tag";
    private const string OutSwitch = "--out";
    private const string CaptureSwitch = "--capture";
    private const string LogFolderSwitch = "--log-dir";
    private const string FitCaptureSuffix = "-fit.png";
    private const string FullZoomCaptureSuffix = "-100.png";
    private const string DarkTheme = "dark";
    private const char SizeSeparator = 'x';
    private const int SizePartCount = 2;
    private const int ArgsPerOption = 2;
    private const int DefaultFrames = 60;
    private const int DefaultWidth = 1600;
    private const int DefaultHeight = 1000;
    private const float DefaultDpi = 96;
    private const string DefaultTag = "run";
    private const int SuccessExitCode = 0;
    private const int FailedExitCode = 1;
    private const int InvalidArgumentsExitCode = 2;

    private static readonly string[] knownSwitches = [BenchmarkSwitch, FramesSwitch, SizeSwitch, DpiSwitch, ThemeSwitch, TagSwitch, OutSwitch, CaptureSwitch, LogFolderSwitch];

    private readonly DiagramEditor editor;
    private readonly AppTextFont textFont;
    private Dictionary<string, string> options = new(StringComparer.Ordinal);

    /// <summary>The editor comes with in-memory settings, because a benchmark never touches the user's settings file.</summary>
    public ShellBenchmarkMode(DiagramEditor editor, AppTextFont textFont)
    {
        this.editor = editor;
        this.textFont = textFont;
    }

    /// <summary>Returns true when the command line asks for a benchmark.</summary>
    public static bool IsRequested(IReadOnlyList<string> commandLine)
    {
        // The first entry is the executable path.
        return commandLine.Skip(1).Contains(BenchmarkSwitch, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Returns the --log-dir folder for the crash log, or null to log to standard error only.</summary>
    public static string? LogFolder(IReadOnlyList<string> commandLine)
    {
        var args = commandLine.Skip(1).ToList();
        return TryReadPairs(args, out var parsed, out _) && parsed.TryGetValue(LogFolderSwitch, out var folder) ? Path.GetFullPath(folder) : null;
    }

    /// <summary>Starts the benchmark the command line asks for; the run exits the app when it ends.</summary>
    public void Start(IReadOnlyList<string> commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        var args = commandLine.Skip(1).ToList();
        if (!TryReadPairs(args, out var parsed, out var error))
        {
            Finish(InvalidArgumentsExitCode, $"{error} {Usage}");
            return;
        }

        options = parsed;
        _ = RunAsync();
    }

    private static bool TryReadPairs(List<string> args, out Dictionary<string, string> parsed, out string error)
    {
        parsed = new Dictionary<string, string>(StringComparer.Ordinal);
        error = string.Empty;
        for (var index = 0; index < args.Count; index += ArgsPerOption)
        {
            var name = args[index].ToLowerInvariant();
            if (!knownSwitches.Contains(name) || index + 1 >= args.Count || !parsed.TryAdd(name, args[index + 1]))
            {
                error = $"Unknown, repeated or incomplete argument '{args[index]}'.";
                return false;
            }
        }

        return true;
    }

    // Every failure ends the process with a non-zero code and a message instead of leaving it running.
    private async Task RunAsync()
    {
        try
        {
            var path = Path.GetFullPath(options[BenchmarkSwitch]);
            var json = await File.ReadAllTextAsync(path);
            var opening = new OpeningTimes(TimeMs(() => Open(json)), 0, 0);
            var theme = options.GetValueOrDefault(ThemeSwitch) == DarkTheme ? ElementTheme.Dark : ElementTheme.Light;
            var benchmark = new CanvasBenchmark(editor, CanvasThemeResources.ResolveColors(theme, false), textFont, ParseSize(), ParseDpi());

            // The benchmark installs the canvas label measurer, which files every labelled wire again; reopening then shows what measured widths save.
            opening = opening with { LabelsMs = TimeMs(editor.Spatial.Refresh), ReopenMs = TimeMs(() => Open(json)) };
            var timings = await benchmark.RunAsync(ParseInt(FramesSwitch, DefaultFrames));
            if (options.TryGetValue(CaptureSwitch, out var capture))
            {
                var prefix = Path.GetFullPath(capture);
                await benchmark.CaptureAsync(prefix + FitCaptureSuffix, prefix + FullZoomCaptureSuffix);
            }

            var report = Report(path, opening, timings);
            Finish(SuccessExitCode, report + await WriteReportAsync(report));
        }
        catch (Exception exception)
        {
            Finish(FailedExitCode, $"Benchmark failed: {exception}");
        }
    }

    // The report always goes to standard output; only --out also writes it to a file.
    private async Task<string> WriteReportAsync(string report)
    {
        if (!options.TryGetValue(OutSwitch, out var outPath))
        {
            return string.Empty;
        }

        var output = Path.GetFullPath(outPath);
        await File.WriteAllTextAsync(output, report);
        return Environment.NewLine + $"Benchmark written to {output}";
    }

    private static double TimeMs(Action action)
    {
        var start = Stopwatch.GetTimestamp();
        action();
        return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    // Opening includes building the spatial index, which the editor otherwise defers to the first frame.
    private void Open(string json)
    {
        editor.Load(json);
        editor.Spatial.Refresh();
    }

    private string Report(string path, OpeningTimes opening, IReadOnlyList<CanvasBenchmarkTimings> timings)
    {
        var size = ParseSize();
        var text = new StringBuilder();
        text.AppendLine(Invariant($"# Canvas frame benchmark: {Path.GetFileName(path)} ({options.GetValueOrDefault(TagSwitch, DefaultTag)})"));
        text.AppendLine();
        text.AppendLine(Invariant($"{editor.Document.Nodes.Count} nodes, {editor.Document.Wires.Count} wires; viewport {size.Width}x{size.Height} DIPs at {ParseDpi()} DPI; times in ms."));
        text.AppendLine();
        text.AppendLine(Invariant($"File opened in {opening.OpenMs:0} ms; wire labels measured in {opening.LabelsMs:0} ms; reopened with measured labels in {opening.ReopenMs:0} ms."));
        text.AppendLine();
        text.AppendLine(CanvasBenchmarkTimings.Header);
        text.AppendLine(CanvasBenchmarkTimings.Divider);
        foreach (var segment in timings)
        {
            text.AppendLine(segment.Row());
        }

        return text.ToString();
    }

    private Size ParseSize()
    {
        if (!options.TryGetValue(SizeSwitch, out var value))
        {
            return new Size(DefaultWidth, DefaultHeight);
        }

        var parts = value.ToLowerInvariant().Split(SizeSeparator);
        if (parts.Length != SizePartCount
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height))
        {
            throw new FormatException($"Invalid size '{value}'. {Usage}");
        }

        return new Size(width, height);
    }

    private float ParseDpi() => ParseInt(DpiSwitch, (int)DefaultDpi);

    private int ParseInt(string name, int fallback)
    {
        if (!options.TryGetValue(name, out var value))
        {
            return fallback;
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number
            : throw new FormatException($"'{value}' is not a positive number for {name}. {Usage}");
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static void Finish(int exitCode, string message)
    {
        var writer = exitCode == SuccessExitCode ? Console.Out : Console.Error;
        writer.WriteLine(message);
        writer.Flush();
        Trace.WriteLine(message);
        Environment.ExitCode = exitCode;
        Application.Current.Exit();
    }

    private readonly record struct OpeningTimes(double OpenMs, double LabelsMs, double ReopenMs);
}
