using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Interaction;

public sealed partial class CanvasInteraction
{
    /// <summary>Press on the canvas, captured by the UI for every button; a quick second press double clicks instead of starting a gesture.</summary>
    public void PointerPressed(CanvasPointerButton button, CanvasPointerInput input)
    {
        ClosePicker();
        RequestLabelEditCommit();
        pointer = input.Position;
        var doubleClick = doubleClicks.Press(input, CanDoubleClick(button));
        DoubleClickJudged?.Invoke(this, doubleClick);
        if (button == CanvasPointerButton.Right || LiveGesture() is not null)
        {
            RequestFocus();
            Publish();
            return;
        }

        animator.Stop();
        fitFollowsViewport = false;
        var world = camera.ScreenToWorld(input.Position);
        if (!doubleClick.IsDoubleClick || !TryDoubleClick(world, input.Position))
        {
            gesture = StartGesture(button, input, world);
        }

        // A double click that opened the label editor leaves focus to it.
        RequestFocus();
        Invalidate();
        Publish();
    }

    public void PointerMoved(CanvasPointerInput input)
    {
        pointer = input.Position;
        if (doubleClicks.Move(input))
        {
            DoubleClickJudged?.Invoke(this, CanvasDoubleClickDecision.Unpaired(CanvasDoubleClickVerdict.Dragged));
        }

        var world = camera.ScreenToWorld(input.Position);
        viewState.CursorWorldPosition = world;
        if (LiveGesture() is { } active)
        {
            gesture = active.Move(input, world);
            DropStaleGesture();
            Invalidate();
        }
        else
        {
            RefreshHover();
        }

        Publish();
    }

    public void PointerReleased(CanvasPointerInput input)
    {
        pointer = input.Position;
        doubleClicks.Release();
        var finished = LiveGesture();
        gesture = null;
        finished?.Release(input, camera.ScreenToWorld(input.Position));
        Invalidate();
        RefreshHover();
        Publish();
    }

    /// <summary>Capture lost or the system cancelled the pointer: the running gesture is cancelled like with Escape.</summary>
    public void PointerCanceled()
    {
        doubleClicks.Reset();
        CancelGesture();
        RefreshHover();
        Publish();
    }

    /// <summary>The pointer left the canvas; hover feedback goes away unless a captured drag is running.</summary>
    public void PointerExited()
    {
        if (gesture is not null)
        {
            return;
        }

        pointer = null;
        RefreshHover();
        Publish();
    }

    /// <summary>Right click or menu key: selects the hit item (or clears the selection) and asks for the context menu; nothing while read-only.</summary>
    public void ContextRequested(GeoPoint screenPoint)
    {
        RequestLabelEditCommit();
        ClosePicker();
        if (IsReadOnly || LiveGesture() is not null)
        {
            Publish();
            return;
        }

        var world = camera.ScreenToWorld(screenPoint);
        var (target, id) = ContextTargetAt(world, screenPoint);
        if (id is not null && !editor.SelectedIds.Contains(id))
        {
            editor.Select(id);
        }
        else if (id is null && editor.SelectedIds.Count > 0)
        {
            editor.ClearSelection();
        }

        ContextMenuRequested?.Invoke(this, new CanvasContextMenuRequestedEventArgs(target, id, screenPoint, world));
        Invalidate();
        Publish();
    }

    private (CanvasContextTarget Target, string? Id) ContextTargetAt(GeoPoint world, GeoPoint screen)
    {
        if (hits.NodeIdAt(world) is { } nodeId)
        {
            return (CanvasContextTarget.Node, nodeId);
        }

        if (hits.WireIdAt(world) is { } wireId)
        {
            return (CanvasContextTarget.Wire, wireId);
        }

        return (hits.SectionTitleIdAt(screen) ?? hits.SectionIdAt(world)) is { } sectionId
            ? (CanvasContextTarget.Section, sectionId)
            : (CanvasContextTarget.Canvas, null);
    }

    // Read-only pans with every button that can drag, whatever the tool.
    private CanvasGesture? StartGesture(CanvasPointerButton button, CanvasPointerInput input, GeoPoint world)
    {
        if (button == CanvasPointerButton.Middle || spaceHeld || IsReadOnly || Tool == EditorTool.Pan)
        {
            return new CanvasGesturePan(gestures, input);
        }

        if (button != CanvasPointerButton.Left)
        {
            return null;
        }

        if (EditorTools.Get(Tool).NodeKind is { } kind)
        {
            return new CanvasGestureDraw(gestures, kind, world);
        }

        return Tool == EditorTool.Wire ? StartWireToolGesture(input, world) : StartSelectToolGesture(input, world);
    }

    // The wire tool drags an end of the selected wire, connects from anywhere on a node (auto side unless a port is hit) and draws a free wire elsewhere.
    private CanvasGesture StartWireToolGesture(CanvasPointerInput input, GeoPoint world)
    {
        if (hits.WireEndAt(world) is { } end)
        {
            return new CanvasGestureReconnect(gestures, end.Id, end.WireEnd, world);
        }

        if (hits.HoverNodeAt(world) is not { } node)
        {
            return new CanvasGestureFreeWire(gestures, world, input.HasAlt);
        }

        return new CanvasGestureConnect(gestures, new DiagramWireEnd.Attached(node.Id, hits.PortAt(node, world)), world);
    }

    private CanvasGesture StartSelectToolGesture(CanvasPointerInput input, GeoPoint world)
    {
        var hit = hits.ResolveSelect(world, input.Position);
        var toggle = input.HasToggleModifier;
        return hit.Kind switch
        {
            CanvasHitKind.CornerHandle or CanvasHitKind.SideHandle => new CanvasGestureResize(gestures, hit.Id, hit.Sides, world),
            CanvasHitKind.WireEnd => new CanvasGestureReconnect(gestures, hit.Id, hit.WireEnd, world),
            CanvasHitKind.SectionTitle or CanvasHitKind.Node => new CanvasGestureMove(gestures, hit.Id, world, toggle),
            CanvasHitKind.Port => new CanvasGestureConnect(gestures, new DiagramWireEnd.Attached(hit.Id, hit.Port), world),
            CanvasHitKind.Wire => StartWireBodyGesture(hit.Id, world, toggle),
            CanvasHitKind.SectionBody => StartSectionBodyGesture(hit.Id, world, toggle),
            _ => new CanvasGestureMarquee(gestures, world, toggle),
        };
    }

    // A free wire drags like a shape; a connected wire only selects, since its route follows its nodes.
    private CanvasGesture StartWireBodyGesture(string wireId, GeoPoint world, bool toggle)
    {
        if (editor.Document.GetWire(wireId).IsFree)
        {
            return new CanvasGestureMove(gestures, wireId, world, toggle);
        }

        return new CanvasGestureWirePress(gestures, wireId, toggle);
    }

    // A selected section drags with its contents like a shape; otherwise its body clicks to select or drags a marquee.
    private CanvasGesture StartSectionBodyGesture(string sectionId, GeoPoint world, bool toggle)
    {
        if (!toggle && editor.SelectedIds.Contains(sectionId))
        {
            return new CanvasGestureMove(gestures, sectionId, world, false);
        }

        return new CanvasGestureSectionPress(gestures, sectionId, world, toggle);
    }

    // A draw tool's first click already placed a shape, and a held Space or read-only pans, so none starts a double click.
    private bool CanDoubleClick(CanvasPointerButton button) =>
        button == CanvasPointerButton.Left && !spaceHeld && !IsReadOnly && EditorTools.Get(Tool).NodeKind is null;

    /// <summary>Edits the label of the shape, section title or wire under the pointer, or with the select tool adds a text node elsewhere.</summary>
    private bool TryDoubleClick(GeoPoint world, GeoPoint screen)
    {
        // Selection handles keep their drag behaviour, so a quick second press on one resizes or reconnects as usual.
        if ((Tool == EditorTool.Select && hits.IsOnSelectionHandle(world, screen)) || (Tool == EditorTool.Wire && hits.WireEndAt(world) is not null))
        {
            return false;
        }

        if ((hits.NodeIdAt(world) ?? hits.SectionTitleIdAt(screen) ?? hits.WireIdAt(world)) is { } id)
        {
            editor.Select(id);
            RequestLabelEdit(id);
            return true;
        }

        if (Tool != EditorTool.Select)
        {
            return false;
        }

        RequestLabelEdit(editor.AddNode(DiagramNodeKind.Text, world).Id);
        return true;
    }
}
