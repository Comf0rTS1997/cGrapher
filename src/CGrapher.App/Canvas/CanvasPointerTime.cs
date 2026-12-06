namespace CGrapher.App.Canvas;

/// <summary>Converts pointer timestamps, microseconds since boot by the PointerPoint contract, to the milliseconds the canvas interaction uses.</summary>
public static class CanvasPointerTime
{
    public const double MicrosecondsPerMillisecond = 1000;

    public static double ToMilliseconds(ulong timestampMicroseconds) => timestampMicroseconds / MicrosecondsPerMillisecond;
}
