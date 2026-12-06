namespace CGrapher.Core.Interaction;

/// <summary>The system double-click limits: the second press comes within the time and inside a box centred on the first press.</summary>
public sealed record CanvasDoubleClickLimits
{
    /// <summary>Side in DIPs of the box a second finger tap must land in; Windows reports a mouse-sized box only, far too small for a fingertip.</summary>
    public const double TouchBoxSize = 16;

    /// <summary>The box is Width x Height screen DIPs, the size Windows reports for SM_CXDOUBLECLK and SM_CYDOUBLECLK.</summary>
    public CanvasDoubleClickLimits(double maxIntervalMs, double width, double height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxIntervalMs);
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        MaxIntervalMs = maxIntervalMs;
        Width = width;
        Height = height;
    }

    /// <summary>Longest time between the two presses, in milliseconds.</summary>
    public double MaxIntervalMs { get; }

    public double Width { get; }

    public double Height { get; }

    /// <summary>True when the second press is close enough to the first in time and place to complete a double click.</summary>
    public bool Pairs(CanvasPointerInput first, CanvasPointerInput second) => Judge(first, second).IsDoubleClick;

    /// <summary>Judges whether the second press completes a double click with the first; two finger taps get the wider touch box.</summary>
    public CanvasDoubleClickDecision Judge(CanvasPointerInput first, CanvasPointerInput second)
    {
        var interval = second.TimestampMs - first.TimestampMs;
        var offset = second.Position - first.Position;
        var touch = first.IsTouch && second.IsTouch;
        var width = touch ? Math.Max(Width, TouchBoxSize) : Width;
        var height = touch ? Math.Max(Height, TouchBoxSize) : Height;
        var verdict = interval switch
        {
            < 0 => CanvasDoubleClickVerdict.OutOfOrder,
            _ when interval > MaxIntervalMs => CanvasDoubleClickVerdict.TooLate,
            _ when Math.Abs(offset.X) > width / 2 || Math.Abs(offset.Y) > height / 2 => CanvasDoubleClickVerdict.TooFar,
            _ => CanvasDoubleClickVerdict.Paired,
        };
        return new CanvasDoubleClickDecision(verdict, interval, offset);
    }
}
