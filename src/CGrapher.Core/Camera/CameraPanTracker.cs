using CGrapher.Core.Geometry;

namespace CGrapher.Core.Camera;

/// <summary>Tracks a smoothed pan velocity during a drag so the release can start inertia.</summary>
public sealed class CameraPanTracker
{
    /// <summary>A release later than this after the last move counts as a stop, not a fling.</summary>
    public const double ReleaseWindowMs = 80;

    private const double Smoothing = .5;
    private const double MinIntervalMs = 1;

    private double lastTimestampMs;

    /// <summary>Smoothed velocity in screen pixels per millisecond.</summary>
    public GeoPoint Velocity { get; private set; }

    public void Begin(double timestampMs)
    {
        lastTimestampMs = timestampMs;
        Velocity = default;
    }

    /// <summary>Records a pan movement in screen pixels at the given time.</summary>
    public void Track(GeoPoint delta, double timestampMs)
    {
        var interval = Math.Max(MinIntervalMs, timestampMs - lastTimestampMs);
        Velocity = (Velocity * Smoothing) + (delta / interval * Smoothing);
        lastTimestampMs = timestampMs;
    }

    /// <summary>Velocity to hand to <see cref="CameraAnimator.StartInertia"/>, or zero when the pointer had stopped.</summary>
    public GeoPoint ReleaseVelocity(double timestampMs) => timestampMs - lastTimestampMs < ReleaseWindowMs ? Velocity : default;
}
