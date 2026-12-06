using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Palette;

/// <summary>Resolves diagram colours to concrete light/dark fill and stroke values.</summary>
public static class PaletteResolver
{
    private const double LightCustomFillMix = .84;
    private const double DarkCustomFillMix = .72;
    private const double MaxChannel = 255;

    private static readonly PaletteRgb lightCustomFillTarget = PaletteRgb.Parse("#ffffff");
    private static readonly PaletteRgb darkCustomFillTarget = PaletteRgb.Parse("#1c1c1c");
    private static readonly PaletteRgb lightDefaultText = PaletteRgb.Parse("#1b1b1b");
    private static readonly PaletteRgb darkDefaultText = PaletteRgb.Parse("#ffffff");

    // Indexed by PaletteKey; each entry holds light fill, light stroke, dark fill, dark stroke.
    private static readonly PaletteSwatch[][] swatches =
    [
        Entry("#e3eefa", "#0f6cbd", "#13304b", "#4aa0f0"),
        Entry("#ddf3f1", "#03787c", "#0f3533", "#45bcbf"),
        Entry("#e3f3df", "#107c10", "#18361a", "#5cb85c"),
        Entry("#fdf5d3", "#a37c00", "#3a3212", "#e0bd3e"),
        Entry("#fde8dc", "#c4500f", "#40240f", "#f08b54"),
        Entry("#fce3e5", "#c42b1c", "#3f1b1d", "#f0787b"),
        Entry("#efe7f8", "#7e5bb5", "#2d2340", "#b597e3"),
        Entry("#f0f0f0", "#6b6b6b", "#323232", "#a3a3a3"),
    ];

    /// <summary>Built-in keys in swatch order.</summary>
    public static IReadOnlyList<PaletteKey> Keys { get; } = Enum.GetValues<PaletteKey>();

    public static PaletteSwatch Swatch(PaletteKey key, PaletteTheme theme)
    {
        if (!Enum.IsDefined(key))
        {
            throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown palette key.");
        }

        return swatches[(int)key][(int)theme];
    }

    /// <summary>Fill and stroke for a palette key or a custom colour mixed toward the theme background.</summary>
    public static PaletteSwatch Swatch(DiagramColor color, PaletteTheme theme)
    {
        if (color.Key is { } key)
        {
            return Swatch(key, theme);
        }

        var stroke = color.Rgb!.Value;
        var fill = theme == PaletteTheme.Dark
            ? Mix(stroke, darkCustomFillTarget, DarkCustomFillMix)
            : Mix(stroke, lightCustomFillTarget, LightCustomFillMix);
        return new PaletteSwatch(fill, stroke);
    }

    /// <summary>Concrete text colour, or null when the text colour is automatic.</summary>
    public static PaletteRgb? TextColor(DiagramColor? textColor, PaletteTheme theme)
    {
        if (textColor is not { } color)
        {
            return null;
        }

        return color.Rgb ?? Swatch(color, theme).Stroke;
    }

    /// <summary>Theme text colour used where an automatic colour needs a concrete value.</summary>
    public static PaletteRgb DefaultTextColor(PaletteTheme theme) => theme == PaletteTheme.Dark ? darkDefaultText : lightDefaultText;

    /// <summary>Linear per-channel mix from a toward b, rounded like the design prototype.</summary>
    public static PaletteRgb Mix(PaletteRgb a, PaletteRgb b, double t) =>
        new(MixChannel(a.R, b.R, t), MixChannel(a.G, b.G, t), MixChannel(a.B, b.B, t));

    /// <summary>"Blue" for palette keys, "#AABBCC" for custom colours.</summary>
    public static string DisplayName(DiagramColor color) =>
        color.Key is { } key ? key.ToString() : color.Rgb!.Value.ToHex().ToUpperInvariant();

    private static byte MixChannel(byte from, byte to, double t) =>
        (byte)Math.Clamp(GeoMath.RoundHalfUp(from + ((to - from) * t)), 0, MaxChannel);

    private static PaletteSwatch[] Entry(string lightFill, string lightStroke, string darkFill, string darkStroke) =>
    [
        new PaletteSwatch(PaletteRgb.Parse(lightFill), PaletteRgb.Parse(lightStroke)),
        new PaletteSwatch(PaletteRgb.Parse(darkFill), PaletteRgb.Parse(darkStroke)),
    ];
}
