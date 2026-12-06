using System.Globalization;
using CGrapher.App.Common;
using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Interaction;
using CGrapher.Core.Settings;

namespace CGrapher.App.Canvas;

/// <summary>Creates the controller of one canvas view, wired to the shared editor and view state.</summary>
public sealed class CanvasInteractionFactory
{
    private readonly DiagramEditor editor;
    private readonly CanvasViewState viewState;
    private readonly CanvasSystemDoubleClick doubleClick;
    private readonly AppInputTrace trace;

    public CanvasInteractionFactory(DiagramEditor editor, CanvasViewState viewState, CanvasSystemDoubleClick doubleClick, AppInputTrace trace)
    {
        this.editor = editor;
        this.viewState = viewState;
        this.doubleClick = doubleClick;
        this.trace = trace;
    }

    /// <summary>The camera, animator, pan tracker and label measurer belong to the calling view; double-click limits are read from Windows now.</summary>
    public CanvasInteraction Create(CameraState camera, CameraAnimator animator, CameraPanTracker panTracker, ICanvasLabelMeasurer labels)
    {
        var limits = doubleClick.Current();
        trace.Write(CanvasInputTraceText.DoubleClickArea, string.Create(CultureInfo.InvariantCulture, $"limits time={limits.MaxIntervalMs}ms box={limits.Width}x{limits.Height}"));
        return new CanvasInteraction(editor, viewState, camera, animator, panTracker, labels, limits);
    }
}
