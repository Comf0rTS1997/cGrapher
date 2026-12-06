using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>Glyph outlines from the renderer, for vector exports that draw text as shapes.</summary>
public interface IExportGlyphOutlines
{
    /// <summary>Filled outline of one line with the left end of its baseline at the origin, the underline included when the font has one.</summary>
    GeoPath LineOutline(string text, ExportFont font);
}
