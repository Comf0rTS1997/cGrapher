using System.Text;

namespace CGrapher.Pdf;

/// <summary>A TrueType font in one document, embedded as a Type0 font with Identity-H encoding; only the glyphs drawn with it are embedded.</summary>
public sealed class PdfFont
{
    private readonly PdfDocument owner;
    private readonly HashSet<ushort> glyphs = [0];
    private readonly Dictionary<ushort, string> shown = [];
    private readonly Dictionary<int, ushort> characters = [];
    private PdfReference? reference;

    internal PdfFont(PdfDocument owner, PdfTrueTypeFont program)
    {
        this.owner = owner;
        Program = program;
    }

    public PdfTrueTypeFont Program { get; }

    /// <summary>Maps the text to glyphs character by character; check <see cref="PdfGlyphRun.MissingCharacters"/> before drawing it.</summary>
    public PdfGlyphRun CreateRun(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var runeGlyphs = new List<ushort>(text.Length);
        var runes = new List<Rune>(text.Length);
        var missing = new List<Rune>();
        long advance = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (!Program.TryGetGlyph(rune.Value, out var glyph))
            {
                missing.Add(rune);
                continue;
            }

            runeGlyphs.Add(glyph);
            runes.Add(rune);
            advance += Program.AdvanceWidth(glyph);
        }

        return new PdfGlyphRun(this, text, [.. runeGlyphs], [.. runes], [.. missing], advance);
    }

    internal void EnsureOwner(PdfDocument document)
    {
        if (!ReferenceEquals(owner, document))
        {
            throw new ArgumentException("The font belongs to another document.");
        }
    }

    /// <summary>Records the run's glyphs, and the glyphs composite ones are built from, for the subset; returns the font's object.</summary>
    internal PdfReference Use(PdfGlyphRun run)
    {
        // Components are collected before anything is recorded, so a malformed glyph leaves the font unchanged.
        var added = new HashSet<ushort>();
        foreach (var glyph in run.Glyphs)
        {
            AddWithComponents(glyph, added);
        }

        glyphs.UnionWith(added);
        for (var i = 0; i < run.Glyphs.Count; i++)
        {
            shown.TryAdd(run.Glyphs[i], run.Characters[i].ToString());
            characters.TryAdd(run.Characters[i].Value, run.Glyphs[i]);
        }

        reference ??= owner.Objects.Reserve();
        return reference;
    }

    /// <summary>Writes the font's objects when anything was drawn with it.</summary>
    internal void Finish(PdfObjectTable objects)
    {
        if (reference is null)
        {
            return;
        }

        var program = Program.Embedding == PdfFontEmbedding.FullFontOnly
            ? Program.Data.ToArray()
            : PdfTrueTypeSubsetter.Subset(Program, glyphs, characters);
        PdfFontObjects.Write(objects, reference, Program, program, shown, glyphs);
    }

    private void AddWithComponents(ushort glyph, HashSet<ushort> added)
    {
        var pending = new Stack<ushort>();
        pending.Push(glyph);
        while (pending.Count > 0)
        {
            var next = pending.Pop();
            if (glyphs.Contains(next) || !added.Add(next))
            {
                continue;
            }

            foreach (var component in Program.ComponentsOf(next))
            {
                pending.Push(component);
            }
        }
    }
}
