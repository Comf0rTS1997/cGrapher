using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Wheel or touchpad scroll at a screen point; like DOM wheel events, positive deltas scroll right and down.</summary>
public readonly record struct CanvasWheelInput(GeoPoint Position, double DeltaX, double DeltaY, CanvasWheelDeltaMode Mode, CanvasModifiers Modifiers)
{
    /// <summary>Windows wheel delta of one mouse-wheel notch.</summary>
    public const double WheelDeltaPerNotch = 120;

    /// <summary>Pixel distance of one notch as Chromium-based browsers report it, so the design's wheel rates carry over.</summary>
    public const double PixelsPerNotch = 100;

    /// <summary>Converts a Windows wheel delta (positive = wheel away from the user, or tilted right) into a pixel input.</summary>
    public static CanvasWheelInput FromWheelDelta(GeoPoint position, double wheelDelta, bool isHorizontal, CanvasModifiers modifiers)
    {
        var pixels = wheelDelta / WheelDeltaPerNotch * PixelsPerNotch;
        return isHorizontal
            ? new CanvasWheelInput(position, pixels, 0, CanvasWheelDeltaMode.Pixel, modifiers)
            : new CanvasWheelInput(position, 0, -pixels, CanvasWheelDeltaMode.Pixel, modifiers);
    }
}
