using CGrapher.Core.Export;
using CGrapher.Core.Geometry;

namespace CGrapher.Core.Tests.Export;

/// <summary>Draws every visible character as a box sitting on the baseline, so tests can count glyphs.</summary>
internal sealed class ExportTestGlyphOutlines : IExportGlyphOutlines
{
    public const double GlyphHeightRatio = .7;

    public List<string> Lines { get; } = [];

    public GeoPath LineOutline(string text, ExportFont font)
    {
        Lines.Add(text);
        var advance = ExportTestTextLayout.CharWidth(font.Size);
        var height = font.Size * GlyphHeightRatio;
        var builder = new GeoPathBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                continue;
            }

            var left = i * advance;
            builder.MoveTo(left, -height).LineTo(left + advance, -height).LineTo(left + advance, 0).LineTo(left, 0).Close();
        }

        return builder.Build();
    }
}
