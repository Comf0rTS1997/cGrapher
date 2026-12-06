using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>Theme colours the canvas draws with besides the palette.</summary>
public sealed record ExportSceneColors(
    PaletteTheme Theme,
    ExportColor Background,
    ExportColor GridDot,
    ExportColor GridMajorDot,
    ExportColor TextPrimary,
    ExportColor TextSecondary)
{
    // Mirrors CgCanvasBackgroundColor and the grid dots in AppTheme.xaml plus the WinUI text brushes, so exports match the canvas.
    public static ExportSceneColors Light { get; } = new(
        PaletteTheme.Light,
        ExportColor.FromArgb(0xFFFBFBFB),
        ExportColor.FromArgb(0x21000000),
        ExportColor.FromArgb(0x3D000000),
        ExportColor.FromArgb(0xE4000000),
        ExportColor.FromArgb(0x9E000000));

    // Mirrors the Dark theme dictionary of AppTheme.xaml and the WinUI dark text brushes.
    public static ExportSceneColors Dark { get; } = new(
        PaletteTheme.Dark,
        ExportColor.FromArgb(0xFF1C1C1C),
        ExportColor.FromArgb(0x17FFFFFF),
        ExportColor.FromArgb(0x2EFFFFFF),
        ExportColor.FromArgb(0xFFFFFFFF),
        ExportColor.FromArgb(0xC5FFFFFF));

    public static ExportSceneColors For(PaletteTheme theme) => theme switch
    {
        PaletteTheme.Light => Light,
        PaletteTheme.Dark => Dark,
        _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown palette theme."),
    };
}
