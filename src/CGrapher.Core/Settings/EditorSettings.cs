using CGrapher.Core.Common;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Settings;

/// <summary>User preferences shared by the editor and the UI.</summary>
public sealed class EditorSettings : ObservableObject
{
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
