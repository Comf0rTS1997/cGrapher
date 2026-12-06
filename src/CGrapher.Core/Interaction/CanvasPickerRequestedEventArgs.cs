using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Shape picker request for a wire dropped on empty canvas.</summary>
public sealed class CanvasPickerRequestedEventArgs(GeoPoint screenPoint, GeoPoint worldPoint) : EventArgs
{
    /// <summary>Release point in canvas-local DIPs; the design opens the picker 8 DIPs below and right of it.</summary>
    public GeoPoint ScreenPoint { get; } = screenPoint;

    /// <summary>World point where the new wire end will go.</summary>
    public GeoPoint WorldPoint { get; } = worldPoint;
}
