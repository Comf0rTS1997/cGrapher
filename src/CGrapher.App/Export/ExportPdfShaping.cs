using System.Globalization;
using System.Text;

namespace CGrapher.App.Export;

/// <summary>Tells whether text needs shaping that one-glyph-per-character PDF text cannot give: combining marks, invisible format characters, or joining, right-to-left and Indic scripts.</summary>
internal static class ExportPdfShaping
{
    // Blocks of scripts whose glyphs join, reorder or run right to left: Hebrew to Arabic Extended, Indic, Tibetan, Myanmar,
    // Hangul Jamo, Khmer and Mongolian, the Hebrew and Arabic presentation forms, and the right-to-left planes.
    private static readonly (int First, int Last)[] complexBlocks =
    [
        (0x0590, 0x08FF),
        (0x0900, 0x0DFF),
        (0x0F00, 0x109F),
        (0x1100, 0x11FF),
        (0x1780, 0x18AF),
        (0xFB1D, 0xFDFF),
        (0xFE70, 0xFEFF),
        (0x10800, 0x10FFF),
        (0x1E800, 0x1EFFF),
    ];

    public static bool NeedsShaping(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var rune in text.EnumerateRunes())
        {
            if (IsMarkOrFormat(rune) || complexBlocks.Any(block => rune.Value >= block.First && rune.Value <= block.Last))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMarkOrFormat(Rune rune) => Rune.GetUnicodeCategory(rune)
        is UnicodeCategory.NonSpacingMark
        or UnicodeCategory.SpacingCombiningMark
        or UnicodeCategory.EnclosingMark
        or UnicodeCategory.Format;
}
