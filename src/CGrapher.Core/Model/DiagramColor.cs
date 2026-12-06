using CGrapher.Core.Palette;

namespace CGrapher.Core.Model;

/// <summary>A palette key or a custom RGB colour; the default value is palette blue.</summary>
public readonly record struct DiagramColor
{
    private readonly PaletteKey key;
    private readonly PaletteRgb rgb;

    private DiagramColor(PaletteKey key, PaletteRgb rgb, bool isCustom)
    {
        this.key = key;
        this.rgb = rgb;
        IsCustom = isCustom;
    }

    public static DiagramColor Blue => FromKey(PaletteKey.Blue);

    public static DiagramColor Gray => FromKey(PaletteKey.Gray);

    public bool IsCustom { get; }

    /// <summary>Palette key, or null for custom colours.</summary>
    public PaletteKey? Key => IsCustom ? null : key;

    /// <summary>Custom RGB value, or null for palette colours.</summary>
    public PaletteRgb? Rgb => IsCustom ? rgb : null;

    public static DiagramColor FromKey(PaletteKey key)
    {
        if (!Enum.IsDefined(key))
        {
            throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown palette key.");
        }

        return new DiagramColor(key, default, false);
    }

    public static DiagramColor FromRgb(PaletteRgb rgb) => new(default, rgb, true);

    /// <summary>Parses a lower-case palette key ("blue") or "#rrggbb"; throws FormatException otherwise.</summary>
    public static DiagramColor Parse(string text)
    {
        if (TryParse(text, out var color))
        {
            return color;
        }

        throw new FormatException($"'{text}' is neither a palette colour name nor a #rrggbb colour.");
    }

    public static bool TryParse(string? text, out DiagramColor color)
    {
        color = default;
        if (text is null)
        {
            return false;
        }

        if (PaletteRgb.TryParse(text, out var rgb))
        {
            color = FromRgb(rgb);
            return true;
        }

        foreach (var candidate in PaletteResolver.Keys)
        {
            if (string.Equals(KeyName(candidate), text, StringComparison.Ordinal))
            {
                color = FromKey(candidate);
                return true;
            }
        }

        return false;
    }

    /// <summary>File-format text: the lower-case key name or "#rrggbb".</summary>
    public override string ToString() => IsCustom ? rgb.ToHex() : KeyName(key);

    private static string KeyName(PaletteKey value) => value.ToString().ToLowerInvariant();
}
