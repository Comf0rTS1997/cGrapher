using CGrapher.Core.Model;

namespace CGrapher.App.Canvas;

/// <summary>Effective font of one piece of diagram text; text caches key on it, so a new default or per-item font never reuses a stale layout.</summary>
internal readonly record struct CanvasTextFont(string Family, float Size, bool Bold, bool Italic, bool Underline)
{
    public static CanvasTextFont OfNode(DiagramNode node, DiagramTextMetrics metrics) =>
        Of(metrics.FamilyOf(node), metrics.SizeOf(node), node.TextStyle);

    public static CanvasTextFont OfWire(DiagramWire wire, DiagramTextMetrics metrics) =>
        Of(metrics.FamilyOf(wire.TextStyle), metrics.WireChip(wire.TextStyle).FontSize, wire.TextStyle);

    /// <summary>Section titles take no style of their own: always the default family, semibold, at the title chip size.</summary>
    public static CanvasTextFont OfSectionTitle(DiagramTextMetrics metrics) =>
        new(metrics.DefaultFamily, (float)metrics.SectionChip.FontSize, true, false, false);

    private static CanvasTextFont Of(string family, double size, DiagramTextStyle style) =>
        new(family, (float)size, style.Bold, style.Italic, style.Underline);
}
