using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using Windows.UI;

namespace CGrapher.App.Canvas;

/// <summary>Canvas colours resolved for one effective theme.</summary>
internal sealed record CanvasColors(
    PaletteTheme Palette,
    Color Background,
    Color GridDot,
    Color GridMajorDot,
    Color Accent,
    Color AccentSoft,
    Color Guide,
    Color Card,
    Color TextPrimary,
    Color TextSecondary,
    Color TextOnAccent)
{
    public static Color FromRgb(PaletteRgb rgb) => Color.FromArgb(byte.MaxValue, rgb.R, rgb.G, rgb.B);

    public static Color WithOpacity(Color color, double opacity) =>
        Color.FromArgb((byte)Math.Round(color.A * opacity), color.R, color.G, color.B);

    /// <summary>Concrete text colour for a label, or the automatic colour when the label has none.</summary>
    public Color TextColor(DiagramColor? textColor, Color automatic) =>
        PaletteResolver.TextColor(textColor, Palette) is { } rgb ? FromRgb(rgb) : automatic;

    public PaletteSwatch Swatch(DiagramColor color) => PaletteResolver.Swatch(color, Palette);
}
