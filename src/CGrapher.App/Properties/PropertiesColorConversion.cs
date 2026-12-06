using CGrapher.Core.Palette;
using Microsoft.UI;
using UiColor = Windows.UI.Color;

namespace CGrapher.App.Properties;

/// <summary>Converts between palette RGB values and opaque XAML colours.</summary>
internal static class PropertiesColorConversion
{
    private const byte Opaque = byte.MaxValue;

    public static UiColor ToUiColor(PaletteRgb rgb) => ColorHelper.FromArgb(Opaque, rgb.R, rgb.G, rgb.B);

    public static PaletteRgb ToPaletteRgb(UiColor color) => new(color.R, color.G, color.B);
}
