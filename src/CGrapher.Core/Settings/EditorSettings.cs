using CGrapher.Core.Common;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Settings;

/// <summary>User preferences shared by the editor and the UI.</summary>
public sealed class EditorSettings : ObservableObject
{
    public const double MinFontSize = DiagramTextStyle.MinFontSize;

    public const double MaxFontSize = DiagramTextStyle.MaxFontSize;

    public EditorTheme Theme
    {
        get;
        set => SetProperty(ref field, value, nameof(Theme));
    } = EditorTheme.System;

    public EditorWheelMode WheelMode
    {
        get;
        set => SetProperty(ref field, value, nameof(WheelMode));
    } = EditorWheelMode.Pan;

    public bool ShowCanvasDots
    {
        get;
        set => SetProperty(ref field, value, nameof(ShowCanvasDots));
    } = true;

    /// <summary>Snaps moves, resizes and placement to the 10-unit grid; holding Alt bypasses it.</summary>
    public bool SnapToGrid
    {
        get;
        set => SetProperty(ref field, value, nameof(SnapToGrid));
    } = true;

    /// <summary>Aligns dragged nodes to edges and centres of nearby nodes.</summary>
    public bool SmartGuides
    {
        get;
        set => SetProperty(ref field, value, nameof(SmartGuides));
    } = true;

    /// <summary>Routing given to newly created wires.</summary>
    public DiagramRouting DefaultWireRouting
    {
        get;
        set => SetProperty(ref field, value, nameof(DefaultWireRouting));
    } = DiagramRouting.Elbow;

    /// <summary>Font family of text without a family of its own; throws for an empty name.</summary>
    public string DefaultFontFamily
    {
        get;
        set
        {
            if (!DiagramTextStyle.IsValidFontFamily(value))
            {
                throw new ArgumentException("The default font family must not be empty.", nameof(value));
            }

            if (string.Equals(value, field, StringComparison.Ordinal))
            {
                return;
            }

            // The metrics change first so listeners to this property already read the new ones.
            TextMetrics = new DiagramTextMetrics(value, DefaultFontSize);
            SetProperty(ref field, value, nameof(DefaultFontFamily));
        }
    } = DiagramTextMetrics.DefaultFontFamily;

    /// <summary>Shape label size for text without its own size, clamped to the font size range; other text kinds scale with it.</summary>
    public double DefaultFontSize
    {
        get;
        set
        {
            var clamped = DiagramTextStyle.ClampFontSize(value);
            if (clamped == field)
            {
                return;
            }

            // The metrics change first so listeners to this property already read the new ones.
            TextMetrics = new DiagramTextMetrics(DefaultFontFamily, clamped);
            SetProperty(ref field, clamped, nameof(DefaultFontSize));
        }
    } = DiagramTextMetrics.DefaultFontSize;

    /// <summary>Text metrics for the default font family and size, replaced whenever either changes.</summary>
    public DiagramTextMetrics TextMetrics { get; private set; } = DiagramTextMetrics.Default;

    public bool MinimapVisible
    {
        get;
        set => SetProperty(ref field, value, nameof(MinimapVisible));
    } = true;

    public bool PropertiesPaneVisible
    {
        get;
        set => SetProperty(ref field, value, nameof(PropertiesPaneVisible));
    } = true;

    /// <summary>Palette theme for this preference given whether the operating system currently uses a dark theme.</summary>
    public PaletteTheme ResolvePaletteTheme(bool systemUsesDarkTheme) => Theme switch
    {
        EditorTheme.Light => PaletteTheme.Light,
        EditorTheme.Dark => PaletteTheme.Dark,
        _ => systemUsesDarkTheme ? PaletteTheme.Dark : PaletteTheme.Light,
    };
}
