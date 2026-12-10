using System.Text.Json;
using CGrapher.Core.Export;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;

namespace CGrapher.App.Shell;

/// <summary>JSON shape of settings.json; every member is nullable so missing entries keep their defaults.</summary>
internal sealed class ShellSettingsDto
{
    public EditorTheme? Theme { get; set; }

    public EditorWheelMode? WheelMode { get; set; }

    public bool? ShowCanvasDots { get; set; }

    public bool? SnapToGrid { get; set; }

    public bool? SmartGuides { get; set; }

    public DiagramRouting? DefaultWireRouting { get; set; }

    public string? DefaultFontFamily { get; set; }

    public double? DefaultFontSize { get; set; }

    public bool? MinimapVisible { get; set; }

    public bool? PropertiesPaneVisible { get; set; }

    public ExportFormat? LastExportFormat { get; set; }

    /// <summary>Gets or sets the last export options of each format, kept raw so Core's own JSON contract reads and validates them.</summary>
    public List<JsonElement>? ExportOptions { get; set; }
}
