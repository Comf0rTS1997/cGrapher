using System.Globalization;
using System.Text;

namespace CGrapher.Pdf;

/// <summary>Text mapped to glyphs of one font, one glyph per character without shaping or ligatures; characters the font lacks are listed instead.</summary>
public sealed class PdfGlyphRun
{
    private const string CodePointFormat = "X4";
    private const string CodePointPrefix = "U+";
    private const string ListSeparator = ", ";

    private readonly long advance;

    internal PdfGlyphRun(PdfFont font, string text, ushort[] glyphs, Rune[] characters, Rune[] missingCharacters, long advance)
    {
        Font = font;
        Text = text;
        Glyphs = glyphs;
        Characters = characters;
        MissingCharacters = missingCharacters;
        this.advance = advance;
    }

    public PdfFont Font { get; }

    public string Text { get; }

    /// <summary>Gets the glyph ids in text order.</summary>
    public IReadOnlyList<ushort> Glyphs { get; }

    /// <summary>Gets the character each glyph stands for, for copy and search.</summary>
    public IReadOnlyList<Rune> Characters { get; }

    /// <summary>Gets the characters the font has no glyph for, in text order; draw such text another way.</summary>
    public IReadOnlyList<Rune> MissingCharacters { get; }

    public bool IsComplete => MissingCharacters.Count == 0;

    /// <summary>Sum of the glyphs' advance widths at the font size, in the same units as the size.</summary>
    public double Width(double size) => advance * size / Font.Program.UnitsPerEm;

    internal string DescribeMissing() =>
        string.Join(ListSeparator, MissingCharacters.Select(rune => CodePointPrefix + rune.Value.ToString(CodePointFormat, CultureInfo.InvariantCulture)));
}
