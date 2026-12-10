using System.ComponentModel;
using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Interaction;

/// <summary>UI-free canvas controller: turns pointer, wheel and key input into edits, camera motion and an overlay.</summary>
public sealed partial class CanvasInteraction : ICanvasGestureHost, IDisposable
{
    private readonly DiagramEditor editor;
    private readonly EditorSettings settings;
    private readonly CanvasViewState viewState;
    private readonly CameraState camera;
    private readonly CameraAnimator animator;
    private readonly CanvasHitResolver hits;
    private readonly CanvasGestureContext gestures;
    private readonly CanvasDoubleClickDetector doubleClicks;
    private readonly ICanvasLabelMeasurer labels;
    private CanvasGesture? gesture;
    private CanvasPendingLink? pending;
    private GeoPoint? pointer;
    private string? hoverNodeId;
    private DiagramPortSide? hoverPort;
    private string? hoverWireId;
    private CanvasCursor idleCursor;
    private bool spaceHeld;
    private string? editingObjectId;
    private bool redrawPending;
    private bool ticking;
    private bool fitPending = true;
    private double? nudgeIdleMs;

    /// <summary>The animator must drive the same camera; the label measurer also sizes the wire label chips in the editor's spatial index.</summary>
    public CanvasInteraction(
        DiagramEditor editor,
        CanvasViewState viewState,
        CameraState camera,
        CameraAnimator animator,
        CameraPanTracker panTracker,
        ICanvasLabelMeasurer labels,
        CanvasDoubleClickLimits doubleClickLimits)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(viewState);
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(animator);
        ArgumentNullException.ThrowIfNull(panTracker);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(doubleClickLimits);
        this.editor = editor;
        settings = editor.Settings;
        this.viewState = viewState;
        this.camera = camera;
        this.animator = animator;
        this.labels = labels;
        editor.Spatial.UseLabelMeasurer(labels);
        hits = new CanvasHitResolver(editor, camera, labels);
        gestures = new CanvasGestureContext(editor, camera, animator, panTracker, this);
        doubleClicks = new CanvasDoubleClickDetector(doubleClickLimits);
        viewState.PropertyChanged += OnViewStatePropertyChanged;
        viewState.ZoomRequested += OnZoomRequested;
        editor.Changed += OnEditorChanged;
    }

    /// <summary>Overlay or camera changed; redraw and fetch <see cref="GetOverlay"/> (document edits come from DiagramEditor.Changed).</summary>
    public event EventHandler? RedrawRequested;

    /// <summary>Call <see cref="Tick"/> once per frame until it returns false.</summary>
    public event EventHandler? TickRequested;

    public event EventHandler? CursorChanged;

    /// <summary>A new wire was dropped on empty canvas; show the shape picker and answer with a Complete/Cancel call.</summary>
    public event EventHandler<CanvasPickerRequestedEventArgs>? ShapePickerRequested;

    /// <summary>The shape picker is no longer pending; hide it.</summary>
    public event EventHandler? ShapePickerClosed;

    public event EventHandler<CanvasContextMenuRequestedEventArgs>? ContextMenuRequested;

    /// <summary>Open the in-place label editor; call <see cref="LabelEditEnded"/> once it closes.</summary>
    public event EventHandler<CanvasLabelEditRequestedEventArgs>? LabelEditRequested;

    /// <summary>A press or context request is about to be handled; commit the open label editor synchronously.</summary>
    public event EventHandler? LabelEditCommitRequested;

    /// <summary>A press landed on the canvas; give it keyboard focus. Never raised while a label edit is open, which owns the focus.</summary>
    public event EventHandler? FocusRequested;

    /// <summary>The double-click detector judged a press or saw a drag break a pending pair, for input diagnostics.</summary>
    public event EventHandler<CanvasDoubleClickDecision>? DoubleClickJudged;

    /// <summary>Camera to render with: screen = world * Zoom + Offset.</summary>
    public CameraState Camera => camera;

    public CanvasCursor Cursor { get; private set; }

    public CanvasGestureKind Gesture => gesture?.Kind ?? CanvasGestureKind.None;

    public bool IsPickerOpen => pending is not null;

    public string? EditingObjectId => editingObjectId;

    /// <summary>Milliseconds until <see cref="Tick"/> commits the running burst of arrow-key nudges, or null.</summary>
    public double? NudgeCommitDueInMs => nudgeIdleMs is { } idle ? DiagramEditor.NudgeCommitDelayMs - idle : null;

    private EditorTool Tool => viewState.ActiveTool;

    private bool NeedsTicks => animator.IsRunning || nudgeIdleMs is not null;

    private bool HasViewport => camera.ViewportWidth > 0 && camera.ViewportHeight > 0;

    /// <summary>Opens the label editor for a node, section or wire, as the "Edit text" and "Rename" commands do; an open editor is committed first; ignored while read-only.</summary>
    public void EditLabel(string objectId)
    {
        ArgumentException.ThrowIfNullOrEmpty(objectId);
        if (!editor.Document.ContainsObject(objectId))
        {
            throw new ArgumentException($"No node or wire with id '{objectId}' exists.", nameof(objectId));
        }

        if (IsReadOnly)
        {
            return;
        }

        ClosePicker();
        RequestLabelEditCommit();
        RequestLabelEdit(objectId);
        Publish();
    }

    /// <summary>The in-place label editor closed (committed or cancelled through the editor).</summary>
    public void LabelEditEnded()
    {
        editingObjectId = null;
        Invalidate();
        Publish();
    }

    public void Dispose()
    {
        viewState.PropertyChanged -= OnViewStatePropertyChanged;
        viewState.ZoomRequested -= OnZoomRequested;
        editor.Changed -= OnEditorChanged;

        // The editor can outlive the canvas, and its index must not keep the renderer's text measurement alive.
        if (ReferenceEquals(editor.Spatial.LabelMeasurer, labels))
        {
            editor.Spatial.UseLabelMeasurer(new WireLabelFixedMeasurer());
        }
    }

    void ICanvasGestureHost.CompleteDraw(DiagramNode node)
    {
        SetTool(EditorTool.Select);
        RequestLabelEdit(node.Id);
    }

    private void SetTool(EditorTool tool) => viewState.ActiveTool = tool;

    private void OnViewStatePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(CanvasViewState.IsReadOnly))
        {
            ApplyReadOnly();
            return;
        }

        if (args.PropertyName != nameof(CanvasViewState.ActiveTool))
        {
            return;
        }

        ClosePicker();
        RefreshHover();
        Invalidate();
        Publish();
    }

    private void RequestLabelEdit(string objectId)
    {
        editingObjectId = objectId;
        LabelEditRequested?.Invoke(this, new CanvasLabelEditRequestedEventArgs(objectId));
        Invalidate();
    }

    private void RequestLabelEditCommit()
    {
        if (editingObjectId is not null)
        {
            LabelEditCommitRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    // Focusing the canvas would blur the label editor, whose blur commits and closes it.
    private void RequestFocus()
    {
        if (editingObjectId is null)
        {
            FocusRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Current gesture, dropped first when an outside change invalidated it.</summary>
    private CanvasGesture? LiveGesture()
    {
        if (gesture is { IsStale: true })
        {
            gesture = null;
            Invalidate();
        }

        return gesture;
    }

    /// <summary>Drops a gesture an editor command ended or whose target vanished; the still captured pointer then releases into no gesture.</summary>
    private void DropStaleGesture()
    {
        if (gesture is not { IsStale: true })
        {
            return;
        }

        gesture = null;
        Invalidate();
        RefreshHover();
        Publish();
    }

    private bool CancelGesture()
    {
        if (LiveGesture() is not { } active)
        {
            return false;
        }

        gesture = null;
        active.Cancel();
        Invalidate();
        return true;
    }

    /// <summary>Recomputes the hovered node, its hot port, the hovered wire and the idle cursor at the last pointer position.</summary>
    private void RefreshHover()
    {
        var hoverNode = HoverNodeUnderPointer();
        var port = hoverNode is not null && pointer is { } screen ? hits.PortAt(hoverNode, camera.ScreenToWorld(screen)) : null;
        var selectHit = SelectHitUnderPointer(hoverNode);
        var wireId = selectHit is { Kind: CanvasHitKind.Wire } hit ? hit.Id : null;
        if (hoverNode?.Id != hoverNodeId || port != hoverPort || wireId != hoverWireId)
        {
            hoverNodeId = hoverNode?.Id;
            hoverPort = port;
            hoverWireId = wireId;
            Invalidate();
        }

        idleCursor = IdleCursor(selectHit);
    }

    /// <summary>What a select-tool press would hit at the pointer, or null for other tools, a held Space, read-only or no pointer.</summary>
    private CanvasHit? SelectHitUnderPointer(DiagramNode? hoverNode)
    {
        if (pointer is not { } screen || spaceHeld || IsReadOnly || Tool != EditorTool.Select)
        {
            return null;
        }

        return hits.ResolveSelect(camera.ScreenToWorld(screen), screen, hoverNode);
    }

    private DiagramNode? HoverNodeUnderPointer()
    {
        if (pointer is not { } screen || spaceHeld || IsReadOnly || Tool is not (EditorTool.Select or EditorTool.Wire))
        {
            return null;
        }

        return hits.HoverNodeAt(camera.ScreenToWorld(screen));
    }

    private CanvasCursor IdleCursor(CanvasHit? selectHit)
    {
        if (spaceHeld || IsReadOnly || Tool == EditorTool.Pan)
        {
            return CanvasCursor.Grab;
        }

        if (hoverPort is not null || Tool != EditorTool.Select)
        {
            return CanvasCursor.Crosshair;
        }

        return selectHit is { } hit ? CursorFor(hit) : CanvasCursor.Default;
    }

    private CanvasCursor CursorFor(CanvasHit hit) => hit.Kind switch
    {
        CanvasHitKind.CornerHandle or CanvasHitKind.SideHandle => CanvasGestureResize.CursorFor(hit.Sides),
        CanvasHitKind.Port => CanvasCursor.Crosshair,
        CanvasHitKind.WireEnd or CanvasHitKind.SectionTitle or CanvasHitKind.Node => CanvasCursor.Move,
        CanvasHitKind.SectionBody when editor.SelectedIds.Contains(hit.Id) => CanvasCursor.Move,
        CanvasHitKind.Wire when editor.Document.FindWire(hit.Id) is { IsFree: true } => CanvasCursor.Move,
        CanvasHitKind.Wire => CanvasCursor.Hand,
        _ => CanvasCursor.Default,
    };

    private void Invalidate() => redrawPending = true;

    /// <summary>Raises the change events accumulated by one input call.</summary>
    private void Publish()
    {
        var cursor = gesture?.Cursor ?? idleCursor;
        if (cursor != Cursor)
        {
            Cursor = cursor;
            CursorChanged?.Invoke(this, EventArgs.Empty);
        }

        if (redrawPending)
        {
            redrawPending = false;
            RedrawRequested?.Invoke(this, EventArgs.Empty);
        }

        if (!ticking && NeedsTicks)
        {
            ticking = true;
            TickRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
