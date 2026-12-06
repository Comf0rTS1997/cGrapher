using System.Globalization;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>8-bit colour with straight (not premultiplied) alpha.</summary>
public readonly record struct ExportColor(byte R, byte G, byte B, byte A)
{
    private const int AlphaShift = 24;
    private const int RedShift = 16;
    private const int GreenShift = 8;
    private const uint ChannelMask = 0xFF;

    public static ExportColor White { get; } = new(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);

    public bool IsOpaque => A == byte.MaxValue;

    /// <summary>Alpha as a fraction from 0 to 1.</summary>
    public double Opacity => A / (double)byte.MaxValue;

    public PaletteRgb Rgb => new(R, G, B);

    public static ExportColor FromRgb(PaletteRgb rgb) => new(rgb.R, rgb.G, rgb.B, byte.MaxValue);

    /// <summary>Colour from a XAML-style 0xAARRGGBB value.</summary>
    public static ExportColor FromArgb(uint argb) =>
        new((byte)((argb >> RedShift) & ChannelMask), (byte)((argb >> GreenShift) & ChannelMask), (byte)(argb & ChannelMask), (byte)(argb >> AlphaShift));

    /// <summary>The colour with its alpha scaled, rounded like the canvas's CanvasColors.WithOpacity.</summary>
    public ExportColor WithOpacity(double opacity)
    {
        if (!double.IsFinite(opacity) || opacity < 0 || opacity > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(opacity), opacity, "Opacity must be between 0 and 1.");
        }

        return this with { A = (byte)Math.Round(A * opacity) };
    }

    /// <summary>Lower-case "#rrggbb" without the alpha.</summary>
    public string ToHex() => Rgb.ToHex();

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"#{A:x2}{R:x2}{G:x2}{B:x2}");
}
