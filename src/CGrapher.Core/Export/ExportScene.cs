using CGrapher.Core.Geometry;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>Renderer-neutral display list of one export; Primitives are in draw order and in export coordinates.</summary>
public sealed class ExportScene
{
    internal ExportScene(GeoRect area, GeoRect contentBounds, PaletteTheme theme, ExportColor? background, IReadOnlyList<ExportPrimitive> primitives)
    {
        Area = area;
        ContentBounds = contentBounds;
        Theme = theme;
        Background = background;
        Primitives = primitives;
    }

    /// <summary>Exported area in world coordinates: content plus padding, grown to whole units; export (0, 0) is its top-left.</summary>
    public GeoRect Area { get; }

    /// <summary>Painted content in world coordinates without padding: shapes, wires, labels, captions and section titles.</summary>
    public GeoRect ContentBounds { get; }

    /// <summary>Export width in world units, which is pixels at 1× and SVG user units.</summary>
    public double Width => Area.Width;

    public double Height => Area.Height;

    public PaletteTheme Theme { get; }

    /// <summary>Background colour, also drawn as the first primitive; null when the export is transparent.</summary>
    public ExportColor? Background { get; }

    public IReadOnlyList<ExportPrimitive> Primitives { get; }

    /// <summary>Every primitive depth first, clip-group children included, in draw order.</summary>
    public IEnumerable<ExportPrimitive> AllPrimitives() => Flatten(Primitives);

    /// <summary>Area the same content would get with another padding, so the dialog can update its estimate without rebuilding.</summary>
    public GeoRect AreaWithPadding(double padding) => ExportGeometry.SnapOut(ContentBounds.Inflate(padding));

    private static IEnumerable<ExportPrimitive> Flatten(IEnumerable<ExportPrimitive> primitives)
    {
        foreach (var primitive in primitives)
        {
            yield return primitive;
            if (primitive is not ExportClipGroupPrimitive group)
            {
                continue;
            }

            foreach (var child in Flatten(group.Children))
            {
                yield return child;
            }
        }
    }
}
