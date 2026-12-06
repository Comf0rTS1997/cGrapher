using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>A double-click judgement with the time and screen offset from the first press, when there was one to compare with.</summary>
public readonly record struct CanvasDoubleClickDecision(CanvasDoubleClickVerdict Verdict, double? IntervalMs, GeoPoint? Offset)
{
    public bool IsDoubleClick => Verdict == CanvasDoubleClickVerdict.Paired;

    /// <summary>A judgement made without a first press to compare with.</summary>
    public static CanvasDoubleClickDecision Unpaired(CanvasDoubleClickVerdict verdict) => new(verdict, null, null);
}
