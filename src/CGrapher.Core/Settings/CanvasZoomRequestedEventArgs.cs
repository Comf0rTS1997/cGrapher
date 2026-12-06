namespace CGrapher.Core.Settings;

/// <summary>Zoom request; Value is the target zoom for SetValue and unused otherwise.</summary>
public sealed class CanvasZoomRequestedEventArgs(CanvasZoomRequestKind kind, double value) : EventArgs
{
    public CanvasZoomRequestKind Kind { get; } = kind;

    public double Value { get; } = value;
}
