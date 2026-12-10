using System.Diagnostics;
using System.Text.Json;
using CGrapher.App.Export;
using CGrapher.Core.Export;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;

namespace CGrapher.App.Shell;

/// <summary>Creates the editor settings and export preferences from settings.json and writes them back after every change.</summary>
public sealed partial class ShellSettingsStore
{
    private const string LogPrefix = "[cGrapher] Settings:";
    private const string TempFileSuffix = ".tmp";
    private const string ProblemSeparator = " ";

    private readonly ShellSettingsFile file;
    private readonly ExportOptionsSerializer exportSerializer;
    private readonly Lazy<ShellSettingsDto?> saved;
    private EditorSettings? settings;
    private ExportPreferences? exportPreferences;

    public ShellSettingsStore(ShellSettingsFile file, ExportOptionsSerializer exportSerializer)
    {
        this.file = file;
        this.exportSerializer = exportSerializer;
        saved = new Lazy<ShellSettingsDto?>(() => file.FilePath is { } path ? Read(path) : null);
    }

    /// <summary>Returns settings read from the file (defaults when it is missing or unreadable) that persist themselves.</summary>
    public EditorSettings Load()
    {
        var loaded = new EditorSettings();
        if (file.FilePath is not { } path)
        {
            return loaded;
        }

        if (saved.Value is { } dto)
        {
            Apply(dto, loaded);
        }

        settings = loaded;
        loaded.PropertyChanged += (_, _) => Write(path);
        return loaded;
    }

    /// <summary>Returns the export preferences read from the file (defaults for options that are missing or invalid) that persist themselves.</summary>
    public ExportPreferences LoadExportPreferences()
    {
        var loaded = new ExportPreferences();
        if (file.FilePath is not { } path)
        {
            return loaded;
        }

        if (saved.Value is { } dto)
        {
            loaded.Restore(Defined(dto.LastExportFormat), ReadExportOptions(dto.ExportOptions));
        }

        exportPreferences = loaded;
        loaded.Changed += (_, _) => Write(path);
        return loaded;
    }

    private static ShellSettingsDto? Read(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), ShellSettingsJsonContext.Default.ShellSettingsDto);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            // A damaged settings file must not keep the editor from starting.
            Log($"could not read '{path}', using defaults. {exception.Message}");
            return null;
        }
    }

    private static void Apply(ShellSettingsDto saved, EditorSettings settings)
    {
        settings.Theme = Defined(saved.Theme) ?? settings.Theme;
        settings.WheelMode = Defined(saved.WheelMode) ?? settings.WheelMode;
        settings.ShowCanvasDots = saved.ShowCanvasDots ?? settings.ShowCanvasDots;
        settings.SnapToGrid = saved.SnapToGrid ?? settings.SnapToGrid;
        settings.SmartGuides = saved.SmartGuides ?? settings.SmartGuides;
        settings.DefaultWireRouting = Defined(saved.DefaultWireRouting) ?? settings.DefaultWireRouting;

        // An empty family keeps the default; the size setting clamps an out-of-range size itself.
        settings.DefaultFontFamily = DiagramTextStyle.IsValidFontFamily(saved.DefaultFontFamily) ? saved.DefaultFontFamily : settings.DefaultFontFamily;
        settings.DefaultFontSize = saved.DefaultFontSize is { } size && double.IsFinite(size) ? size : settings.DefaultFontSize;
        settings.MinimapVisible = saved.MinimapVisible ?? settings.MinimapVisible;
        settings.PropertiesPaneVisible = saved.PropertiesPaneVisible ?? settings.PropertiesPaneVisible;
    }

    // Numeric enum values outside the enum would otherwise slip through the string converter.
    private static T? Defined<T>(T? value)
        where T : struct, Enum
    {
        return value is { } candidate && Enum.IsDefined(candidate) ? candidate : null;
    }

    private static void CopyEditorSettings(EditorSettings settings, ShellSettingsDto dto)
    {
        dto.Theme = settings.Theme;
        dto.WheelMode = settings.WheelMode;
        dto.ShowCanvasDots = settings.ShowCanvasDots;
        dto.SnapToGrid = settings.SnapToGrid;
        dto.SmartGuides = settings.SmartGuides;
        dto.DefaultWireRouting = settings.DefaultWireRouting;
        dto.DefaultFontFamily = settings.DefaultFontFamily;
        dto.DefaultFontSize = settings.DefaultFontSize;
        dto.MinimapVisible = settings.MinimapVisible;
        dto.PropertiesPaneVisible = settings.PropertiesPaneVisible;
    }

    private static void Log(string message)
    {
        var line = $"{LogPrefix} {message}";
        Trace.WriteLine(line);
        Console.Error.WriteLine(line);
        Console.Error.Flush();
    }

    // Each format's options are checked on their own, so one invalid entry falls back to defaults without losing the others.
    private List<ExportOptions> ReadExportOptions(List<JsonElement>? elements)
    {
        var options = new List<ExportOptions>();
        foreach (var element in elements ?? [])
        {
            try
            {
                options.Add(exportSerializer.Deserialize(element.GetRawText()));
            }
            catch (ExportException exception)
            {
                // The log stays in English for troubleshooting, with each problem's kind so it can be matched to the dialog's wording.
                var problems = string.Join(ProblemSeparator, exception.Details.Select(problem => $"[{problem.Kind}] {problem.Message}"));
                Log($"ignored saved export settings, using defaults. {problems}");
            }
        }

        return options;
    }

    // Starts from what was read, so a part not loaded yet is written back unchanged and changing one part never drops the other.
    private ShellSettingsDto ToDto()
    {
        var dto = saved.Value ?? new ShellSettingsDto();
        if (settings is not null)
        {
            CopyEditorSettings(settings, dto);
        }

        if (exportPreferences is not null)
        {
            dto.LastExportFormat = exportPreferences.LastFormat;
            dto.ExportOptions = exportPreferences.Remembered
                .Select(options => JsonSerializer.SerializeToElement(options, ExportOptionsJsonContext.Default.ExportOptions))
                .ToList();
        }

        return dto;
    }

    private void Write(string path)
    {
        var json = JsonSerializer.Serialize(ToDto(), ShellSettingsJsonContext.Default.ShellSettingsDto);
        var folder = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException($"Settings path '{path}' has no folder.");
        try
        {
            Directory.CreateDirectory(folder);
            var tempPath = path + TempFileSuffix;
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The change still applies to this session; only persisting it failed.
            Log($"could not write '{path}'. {exception.Message}");
        }
    }
}
