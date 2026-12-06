namespace CGrapher.Core.Export;

/// <summary>Stroke paint and style; dash lengths are absolute world units, not multiples of the width as Win2D expects.</summary>
public sealed record ExportStroke(ExportColor Color, double Width, ExportLineCap Cap, ExportLineJoin Join, IReadOnlyList<double> Dashes)
{
    /// <summary>Win2D's default miter limit, which every canvas stroke uses; SVG's default is 4, so writers must set it.</summary>
    public const double MiterLimit = 10;

    public bool IsDashed => Dashes.Count > 0;

    /// <summary>Win2D's default stroke: flat caps and miter joins, used by shape outlines and sections.</summary>
    public static ExportStroke Plain(ExportColor color, double width) => new(color, width, ExportLineCap.Flat, ExportLineJoin.Miter, []);

    /// <summary>Round caps and joins, used by wires and arrowheads.</summary>
    public static ExportStroke Rounded(ExportColor color, double width) => new(color, width, ExportLineCap.Round, ExportLineJoin.Round, []);

    /// <summary>Round caps, joins and dash caps with absolute dash and gap lengths.</summary>
    public static ExportStroke RoundedDashed(ExportColor color, double width, IReadOnlyList<double> dashes) =>
        new(color, width, ExportLineCap.Round, ExportLineJoin.Round, dashes);
}
