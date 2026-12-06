using System.Globalization;

namespace CGrapher.Core.Palette;

/// <summary>Opaque 8-bit RGB colour.</summary>
public readonly record struct PaletteRgb(byte R, byte G, byte B)
{
    private const int HexLength = 7;
    private const char HexPrefix = '#';
    private const int ChannelDigits = 2;

    /// <summary>Lower-case "#rrggbb" form.</summary>
    public string ToHex() => string.Create(CultureInfo.InvariantCulture, $"#{R:x2}{G:x2}{B:x2}");

    public override string ToString() => ToHex();

    /// <summary>Parses "#rrggbb" (case-insensitive) and throws FormatException otherwise.</summary>
    public static PaletteRgb Parse(string text)
    {
        if (TryParse(text, out var color))
        {
            return color;
        }

        throw new FormatException($"'{text}' is not a #rrggbb colour.");
    }

    public static bool TryParse(string? text, out PaletteRgb color)
    {
        color = default;
        if (text is null || text.Length != HexLength || text[0] != HexPrefix)
        {
            return false;
        }

        var digits = text.AsSpan(1);
        if (!TryParseChannel(digits[..ChannelDigits], out var r)
            || !TryParseChannel(digits.Slice(ChannelDigits, ChannelDigits), out var g)
            || !TryParseChannel(digits.Slice(2 * ChannelDigits, ChannelDigits), out var b))
        {
            return false;
        }

        color = new PaletteRgb(r, g, b);
        return true;
    }

    private static bool TryParseChannel(ReadOnlySpan<char> digits, out byte value) =>
        byte.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
}
