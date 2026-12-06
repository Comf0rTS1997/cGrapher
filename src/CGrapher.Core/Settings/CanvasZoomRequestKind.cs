namespace CGrapher.Core.Settings;

/// <summary>Zoom command raised by the status bar, menus or shortcuts for the canvas to perform.</summary>
public enum CanvasZoomRequestKind
{
    In,
    Out,
    Fit,
    FitSelection,
    Reset,
    SetValue,
}
