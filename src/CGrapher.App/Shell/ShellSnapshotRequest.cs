using System.Globalization;
using CGrapher.Core.Export;
using Microsoft.UI.Xaml;

namespace CGrapher.App.Shell;

/// <summary>Parsed `--snapshot` or `--export` command line: render the main window to a PNG, or export the diagram, and exit instead of running interactively.</summary>
public sealed class ShellSnapshotRequest
{
    public const string Usage = "Usage: CGrapher.App.exe --snapshot <png path> [--theme light|dark] [--size <W>x<H>]"
        + " [--settings <json path>] [--open <file.cgraph>] [--select <id,id,...>] [--edit <id>] [--pane hidden|visible]"
        + " [--dialog settings|about|license|notices|save|export] [--export-format <format>] [--menu app] [--demo] [--log-dir <folder>]"
        + " | CGrapher.App.exe --export png|jpg|bmp|tif|gif|svg|pdf <output path> [--export-options <json path>]"
        + " [--theme light|dark] [--settings <json path>] [--open <file.cgraph>] [--select <id,id,...>] [--log-dir <folder>]";

    public const int DefaultWidth = 1600;
    public const int DefaultHeight = 1000;

    private const string SwitchPrefix = "--";
    private const string ExtensionDot = ".";
    private const string SnapshotSwitch = "--snapshot";
    private const string ExportSwitch = "--export";
    private const string ExportOptionsSwitch = "--export-options";
    private const string ExportFormatSwitch = "--export-format";
    private const string ThemeSwitch = "--theme";
    private const string SizeSwitch = "--size";
    private const string SettingsSwitch = "--settings";
    private const string OpenSwitch = "--open";
    private const string SelectSwitch = "--select";
    private const string EditSwitch = "--edit";
    private const string PaneSwitch = "--pane";
    private const string DialogSwitch = "--dialog";
    private const string MenuSwitch = "--menu";
    private const string DemoSwitch = "--demo";
    private const string LogFolderSwitch = "--log-dir";
    private const char SizeSeparator = 'x';
    private const char IdSeparator = ',';
    private const int SizePartCount = 2;

    // Every option is a switch followed by one value, except --export, which takes the format and the output path, and --demo, which takes none.
    private const int ValuesPerOption = 1;
    private const int ExportValueCount = 2;
    private const int FlagValueCount = 0;

    private static readonly string[] knownSwitches =
    [
        SnapshotSwitch, ExportSwitch, ExportOptionsSwitch, ExportFormatSwitch, ThemeSwitch, SizeSwitch,
        SettingsSwitch, OpenSwitch, SelectSwitch, EditSwitch, PaneSwitch, DialogSwitch, MenuSwitch, DemoSwitch, LogFolderSwitch,
    ];

    // Switches that only make sense when capturing the window.
    private static readonly string[] captureSwitches = [SizeSwitch, EditSwitch, PaneSwitch, DialogSwitch, MenuSwitch, DemoSwitch, ExportFormatSwitch];

    private static readonly Dictionary<string, ApplicationTheme> themes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["light"] = ApplicationTheme.Light,
        ["dark"] = ApplicationTheme.Dark,
    };

    private static readonly Dictionary<string, bool> paneStates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["visible"] = true,
        ["hidden"] = false,
    };

    private static readonly Dictionary<string, ShellSnapshotPopup> dialogs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["settings"] = ShellSnapshotPopup.SettingsDialog,
        ["about"] = ShellSnapshotPopup.AboutDialog,
        ["license"] = ShellSnapshotPopup.LicenseDialog,
        ["notices"] = ShellSnapshotPopup.NoticesDialog,
        ["save"] = ShellSnapshotPopup.SaveChangesDialog,
        ["export"] = ShellSnapshotPopup.ExportDialog,
    };

    private static readonly Dictionary<string, ShellSnapshotPopup> menus = new(StringComparer.OrdinalIgnoreCase)
    {
        ["app"] = ShellSnapshotPopup.AppMenu,
    };

    private ShellSnapshotRequest()
    {
    }

    /// <summary>Gets the absolute path of the PNG to write; empty for an export.</summary>
    public string OutputPath { get; private init; } = string.Empty;

    /// <summary>Gets the format to export the diagram to instead of capturing the window, or null for a snapshot.</summary>
    public ExportFormat? ExportFormat { get; private init; }

    /// <summary>Gets the absolute path of the exported file, or null for a snapshot.</summary>
    public string? ExportPath { get; private init; }

    /// <summary>Gets the saved export options (JSON) to export with, or null for the format's defaults.</summary>
    public string? ExportOptionsPath { get; private init; }

    /// <summary>Gets the format the export dialog opens with, or null for the one used last.</summary>
    public ExportFormat? DialogExportFormat { get; private init; }

    /// <summary>Gets the requested app theme, or null to follow the system.</summary>
    public ApplicationTheme? Theme { get; private init; }

    /// <summary>Gets the window content width in effective pixels, which is also the PNG width.</summary>
    public int Width { get; private init; } = DefaultWidth;

    /// <summary>Gets the window content height in effective pixels, which is also the PNG height.</summary>
    public int Height { get; private init; } = DefaultHeight;

    /// <summary>Gets the settings file to load and persist to, or null to keep default settings in memory.</summary>
    public string? SettingsPath { get; private init; }

    /// <summary>Gets the diagram to load before capturing, or null for a new diagram.</summary>
    public string? OpenPath { get; private init; }

    /// <summary>Gets the node and wire ids to select before capturing.</summary>
    public IReadOnlyList<string> SelectIds { get; private init; } = [];

    /// <summary>Gets the node, wire or section whose label editor is open in the capture, or null for none.</summary>
    public string? EditId { get; private init; }

    /// <summary>Gets whether to show or hide the properties pane, or null to keep the setting.</summary>
    public bool? PaneVisible { get; private init; }

    /// <summary>Gets the dialog or menu to open before capturing.</summary>
    public ShellSnapshotPopup Popup { get; private init; } = ShellSnapshotPopup.None;

    /// <summary>Gets whether to capture the demo mode layout, which in a snapshot keeps the window size instead of going full screen.</summary>
    public bool Demo { get; private init; }

    /// <summary>Gets the folder for the crash log, --log-dir, or null to log to standard error only.</summary>
    public string? LogFolder { get; private init; }

    /// <summary>Gets the reason the arguments were rejected, or null when they are valid.</summary>
    public string? Error { get; private init; }

    /// <summary>Returns null when the command line asks for neither a snapshot nor an export.</summary>
    public static ShellSnapshotRequest? Parse(IReadOnlyList<string> commandLine)
    {
        // The first entry is the executable path.
        var args = commandLine.Skip(1).ToList();
        if (!args.Contains(SnapshotSwitch, StringComparer.OrdinalIgnoreCase) && !args.Contains(ExportSwitch, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            var options = ReadOptions(args);
            return options.ContainsKey(ExportSwitch) ? ParseExport(options) : ParseSnapshot(options);
        }
        catch (FormatException exception)
        {
            return new ShellSnapshotRequest { Error = $"{exception.Message} {Usage}" };
        }
    }

    private static Dictionary<string, string[]> ReadOptions(IReadOnlyList<string> args)
    {
        var options = new Dictionary<string, string[]>(StringComparer.Ordinal);
        for (var index = 0; index < args.Count;)
        {
            var name = args[index].ToLowerInvariant();
            if (!knownSwitches.Contains(name))
            {
                throw new FormatException($"Unknown argument '{args[index]}'.");
            }

            var count = ValueCountOf(name);
            if (index + count >= args.Count)
            {
                throw new FormatException($"Missing value after '{name}'.");
            }

            if (!options.TryAdd(name, args.Skip(index + 1).Take(count).ToArray()))
            {
                throw new FormatException($"'{name}' is given twice.");
            }

            index += count + 1;
        }

        return options;
    }

    private static int ValueCountOf(string name) => name switch
    {
        ExportSwitch => ExportValueCount,
        DemoSwitch => FlagValueCount,
        _ => ValuesPerOption,
    };

    private static ShellSnapshotRequest ParseSnapshot(Dictionary<string, string[]> options)
    {
        if (options.ContainsKey(ExportOptionsSwitch))
        {
            throw new FormatException($"'{ExportOptionsSwitch}' only applies to '{ExportSwitch}'.");
        }

        var popup = ParsePopup(options);
        if (options.ContainsKey(ExportFormatSwitch) && popup != ShellSnapshotPopup.ExportDialog)
        {
            throw new FormatException($"'{ExportFormatSwitch}' only applies to '{DialogSwitch} export'.");
        }

        var (width, height) = Value(options, SizeSwitch) is { } size ? ParseSize(size) : (DefaultWidth, DefaultHeight);
        var settingsPath = ParseSettingsPath(options);
        return new ShellSnapshotRequest
        {
            OutputPath = ParsePath(Value(options, SnapshotSwitch) ?? string.Empty, "snapshot"),
            DialogExportFormat = Value(options, ExportFormatSwitch) is { } format ? ParseFormat(format) : null,
            Theme = ParseTheme(options),
            Width = width,
            Height = height,
            SettingsPath = settingsPath,
            OpenPath = Value(options, OpenSwitch) is { } open ? ParsePath(open, "diagram") : null,
            SelectIds = Value(options, SelectSwitch) is { } ids ? ParseIds(ids) : [],
            EditId = Value(options, EditSwitch) is { } edit ? ParseId(edit) : null,
            PaneVisible = Value(options, PaneSwitch) is { } pane ? Lookup(paneStates, pane, "pane state") : null,
            Popup = popup,
            Demo = options.ContainsKey(DemoSwitch),
            LogFolder = ParseLogFolder(options),
        };
    }

    private static ShellSnapshotRequest ParseExport(Dictionary<string, string[]> options)
    {
        if (options.ContainsKey(SnapshotSwitch))
        {
            throw new FormatException($"Use either '{SnapshotSwitch}' or '{ExportSwitch}', not both.");
        }

        if (captureSwitches.FirstOrDefault(options.ContainsKey) is { } captureOnly)
        {
            throw new FormatException($"'{captureOnly}' only applies to '{SnapshotSwitch}'.");
        }

        var export = options[ExportSwitch];
        var settingsPath = ParseSettingsPath(options);
        return new ShellSnapshotRequest
        {
            ExportFormat = ParseFormat(export[0]),
            ExportPath = ParsePath(export[1], "export"),
            ExportOptionsPath = Value(options, ExportOptionsSwitch) is { } json ? ParsePath(json, "export options") : null,
            Theme = ParseTheme(options),
            SettingsPath = settingsPath,
            OpenPath = Value(options, OpenSwitch) is { } open ? ParsePath(open, "diagram") : null,
            SelectIds = Value(options, SelectSwitch) is { } ids ? ParseIds(ids) : [],
            LogFolder = ParseLogFolder(options),
        };
    }

    private static string? Value(Dictionary<string, string[]> options, string name) =>
        options.TryGetValue(name, out var values) ? values[0] : null;

    private static string? ParseSettingsPath(Dictionary<string, string[]> options) =>
        Value(options, SettingsSwitch) is { } settings ? ParsePath(settings, "settings") : null;

    // A headless run writes only the paths it is given, so without --log-dir it logs to standard error only.
    private static string? ParseLogFolder(Dictionary<string, string[]> options) =>
        Value(options, LogFolderSwitch) is { } folder ? ParsePath(folder, "log folder") : null;

    private static ApplicationTheme? ParseTheme(Dictionary<string, string[]> options) =>
        Value(options, ThemeSwitch) is { } theme ? Lookup(themes, theme, "theme") : null;

    private static ExportFormat ParseFormat(string value)
    {
        if (value.StartsWith(SwitchPrefix, StringComparison.Ordinal) || ExportFormats.FromExtension(ExtensionDot + value) is not { } format)
        {
            throw new FormatException($"Unknown export format '{value}'.");
        }

        return format;
    }

    private static string ParsePath(string value, string description)
    {
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith(SwitchPrefix, StringComparison.Ordinal))
        {
            throw new FormatException($"The {description} path is missing.");
        }

        return Path.GetFullPath(value);
    }

    private static T Lookup<T>(Dictionary<string, T> values, string value, string description)
    {
        return values.TryGetValue(value, out var result) ? result : throw new FormatException($"Unknown {description} '{value}'.");
    }

    private static string[] ParseIds(string value)
    {
        var ids = value.Split(IdSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return ids.Length > 0 ? ids : throw new FormatException($"No ids in '{value}'.");
    }

    private static string ParseId(string value)
    {
        var id = value.Trim();
        if (id.Length == 0 || id.StartsWith(SwitchPrefix, StringComparison.Ordinal))
        {
            throw new FormatException($"The id after '{EditSwitch}' is missing.");
        }

        return id;
    }

    private static ShellSnapshotPopup ParsePopup(Dictionary<string, string[]> options)
    {
        var dialog = Value(options, DialogSwitch);
        var menu = Value(options, MenuSwitch);
        if (dialog is not null && menu is not null)
        {
            throw new FormatException($"Use either '{DialogSwitch}' or '{MenuSwitch}', not both.");
        }

        if (dialog is not null)
        {
            return Lookup(dialogs, dialog, "dialog");
        }

        return menu is null ? ShellSnapshotPopup.None : Lookup(menus, menu, "menu");
    }

    private static (int Width, int Height) ParseSize(string value)
    {
        var parts = value.ToLowerInvariant().Split(SizeSeparator);
        if (parts.Length != SizePartCount
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height))
        {
            throw new FormatException($"Invalid size '{value}'.");
        }

        if (width < MainWindow.MinimumWidth || height < MainWindow.MinimumHeight)
        {
            throw new FormatException($"Size '{value}' is below the {MainWindow.MinimumWidth}x{MainWindow.MinimumHeight} window minimum.");
        }

        return (width, height);
    }
}
