using CGrapher.Core.Camera;
using CGrapher.Core.Common;
using CGrapher.Core.Geometry;

namespace CGrapher.Core.Settings;

/// <summary>View state shared by the canvas and the status bar.</summary>
public sealed class CanvasViewState : ObservableObject
{
    private const double DefaultZoom = 1;
    private const double NoValue = double.NaN;

    /// <summary>Raised when a control asks the canvas to change zoom; the canvas owns the camera and performs it.</summary>
    public event EventHandler<CanvasZoomRequestedEventArgs>? ZoomRequested;

    /// <summary>Current camera zoom, written by the canvas.</summary>
    public double Zoom
    {
        get;
        set => SetProperty(ref field, value, nameof(Zoom));
    } = DefaultZoom;

    /// <summary>World position under the pointer, written by the canvas.</summary>
    public GeoPoint CursorWorldPosition
    {
        get;
        set => SetProperty(ref field, value, nameof(CursorWorldPosition));
    }

    public EditorTool ActiveTool
    {
        get;
        set => SetProperty(ref field, value, nameof(ActiveTool));
    } = EditorTool.Select;

    /// <summary>View-only mode: the canvas still pans and zooms but never edits, selects or switches tools.</summary>
    public bool IsReadOnly
    {
        get;
        set => SetProperty(ref field, value, nameof(IsReadOnly));
    }

    public void RequestZoomIn() => Raise(CanvasZoomRequestKind.In, NoValue);

    public void RequestZoomOut() => Raise(CanvasZoomRequestKind.Out, NoValue);

    public void RequestFit() => Raise(CanvasZoomRequestKind.Fit, NoValue);

    public void RequestFitSelection() => Raise(CanvasZoomRequestKind.FitSelection, NoValue);

    public void RequestReset() => Raise(CanvasZoomRequestKind.Reset, NoValue);

    /// <summary>Asks for an exact zoom, clamped to the camera limits.</summary>
    public void RequestZoomTo(double zoom)
    {
        if (!double.IsFinite(zoom) || zoom <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoom), zoom, "Zoom must be a positive finite number.");
        }

        Raise(CanvasZoomRequestKind.SetValue, CameraMath.ClampZoom(zoom));
    }

    private void Raise(CanvasZoomRequestKind kind, double value) => ZoomRequested?.Invoke(this, new CanvasZoomRequestedEventArgs(kind, value));
}
