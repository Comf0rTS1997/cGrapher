using CGrapher.Core.Geometry;

namespace CGrapher.App.Canvas;

/// <summary>Two-finger touch pinch: turns contact moves into a pan of the fingers' midpoint and a zoom by their spread.</summary>
internal sealed class CanvasPinchTracker
{
    private const int PinchContactCount = 2;
    private const double NoZoom = 1;

    // Fingers closer than this give no stable spread ratio.
    private const double MinSpread = 1;

    private readonly Dictionary<uint, GeoPoint> contacts = [];

    /// <summary>Gets a value indicating whether two tracked fingers are pinching.</summary>
    public bool IsPinching { get; private set; }

    /// <summary>Tracks a new touch contact; returns true when it is the second finger and a pinch begins.</summary>
    public bool Add(uint pointerId, GeoPoint position)
    {
        if (contacts.Count == PinchContactCount)
        {
            return false;
        }

        contacts[pointerId] = position;
        IsPinching = contacts.Count == PinchContactCount;
        return IsPinching;
    }

    public bool Tracks(uint pointerId) => contacts.ContainsKey(pointerId);

    /// <summary>Moves a tracked contact; while pinching returns the step to apply to the camera.</summary>
    public CanvasPinchStep? Move(uint pointerId, GeoPoint position)
    {
        if (!contacts.ContainsKey(pointerId))
        {
            return null;
        }

        var (oldCenter, oldSpread) = Measure();
        contacts[pointerId] = position;
        if (!IsPinching)
        {
            return null;
        }

        var (center, spread) = Measure();
        var zoom = oldSpread < MinSpread || spread < MinSpread ? NoZoom : spread / oldSpread;
        return new CanvasPinchStep(center, center - oldCenter, zoom);
    }

    /// <summary>Forgets a lifted or cancelled contact, which ends a running pinch.</summary>
    public void Remove(uint pointerId)
    {
        if (contacts.Remove(pointerId))
        {
            IsPinching = false;
        }
    }

    private (GeoPoint Center, double Spread) Measure()
    {
        if (contacts.Count != PinchContactCount)
        {
            return (default, 0);
        }

        var first = contacts.Values.First();
        var second = contacts.Values.Last();
        return (first.Lerp(second, CanvasRatios.Half), first.DistanceTo(second));
    }
}

/// <summary>Camera change for one pinch move: pan by the midpoint's travel, then zoom by the factor around the new midpoint.</summary>
internal readonly record struct CanvasPinchStep(GeoPoint Center, GeoPoint Pan, double Zoom);
