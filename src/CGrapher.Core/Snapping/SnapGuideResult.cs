namespace CGrapher.Core.Snapping;

/// <summary>Extra offset that aligns the moving box, plus the guide segments to draw.</summary>
public sealed record SnapGuideResult(double OffsetX, double OffsetY, IReadOnlyList<SnapGuideLine> Lines)
{
    public static SnapGuideResult None { get; } = new(0, 0, []);
}
