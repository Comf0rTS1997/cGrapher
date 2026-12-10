using CGrapher.Core.Model;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>Per-build inputs the drawing steps share; wire label chips fill with the background, or the canvas colour when that is transparent.</summary>
internal sealed record ExportSceneContext(DiagramDocument Document, ExportSceneColors Colors, ExportColor ChipBackground, DiagramTextMetrics TextMetrics)
{
    public PaletteSwatch Swatch(DiagramColor color) => PaletteResolver.Swatch(color, Colors.Theme);
}
