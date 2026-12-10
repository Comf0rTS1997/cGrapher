using System.Collections.Frozen;
using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Snapping;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    private MoveSession? move;

    private enum MoveClickAction
    {
        None,
        SelectOnly,
        Deselect,
    }

    /// <summary>Nodes a running move has dragged past the slop, roots and their contents; empty otherwise.</summary>
    public IReadOnlySet<string> MovingIds => move is { HasMoved: true } session ? session.MovingIds : FrozenSet<string>.Empty;

    /// <summary>Pointer press on a node or wire: updates the selection and starts dragging the selection roots with their contents and the loose ends of the selected wires.</summary>
    public void BeginMove(string objectId, GeoPoint pointer, bool toggleModifier)
    {
        EnsureNoGesture();
        RequireObject(objectId);
        CompletePendingEdit();
        var clickAction = PressSelection(objectId, toggleModifier);
        var roots = Sections.SelectionRoots(selection);
        var origins = Sections.WithDescendants(roots).ToDictionary(node => node.Id, node => node.Bounds.TopLeft, StringComparer.Ordinal);
        var wireOrigins = SelectedWires.Where(HasLooseEnd).ToDictionary(wire => wire.Id, StringComparer.Ordinal);
        var rootBounds = GeoRect.Union(roots.Select(node => node.Bounds).Concat(wireOrigins.Values.SelectMany(LooseEndBoxes)))
            ?? new GeoRect(pointer.X, pointer.Y, 0, 0);
        move = new MoveSession(pointer, roots.Select(node => node.Id).ToArray(), origins, wireOrigins, rootBounds, objectId, clickAction);
        Notify(DiagramEditorChanges.Selection);
    }

    /// <summary>Moves the dragged nodes with grid snapping and smart guides (bypassed while Alt is held).</summary>
    public DiagramEditorMoveFeedback UpdateMove(GeoPoint pointer, double zoom, bool bypassSnapping)
    {
        var session = move ?? throw NoGesture("move");
        var delta = pointer - session.Start;
        if (!session.HasMoved && delta.Length * zoom < HitTestTolerances.DragSlop)
        {
            return DiagramEditorMoveFeedback.NotMoved;
        }

        var startsMoving = !session.HasMoved;
        session.HasMoved = true;
        var (dx, dy) = (delta.X, delta.Y);
        if (!bypassSnapping && settings.SnapToGrid)
        {
            dx = SnapGrid.Snap(session.RootBounds.X + dx) - session.RootBounds.X;
            dy = SnapGrid.Snap(session.RootBounds.Y + dy) - session.RootBounds.Y;
        }

        IReadOnlyList<SnapGuideLine> guides = [];
        if (!bypassSnapping && settings.SmartGuides)
        {
            var aligned = SnapGuides.Align(session.RootBounds.Offset(dx, dy), Document.Nodes, session.MovingIds, zoom);
            dx += aligned.OffsetX;
            dy += aligned.OffsetY;
            guides = aligned.Lines;
        }

        // Snapping holds the offset for many pointer moves; replacing equal records would only re-route wires and redraw.
        if (MoveTo(session, dx, dy) || startsMoving)
        {
            Notify(DiagramEditorChanges.Content);
        }

        return new DiagramEditorMoveFeedback(true, DropTargetOf(session), guides);
    }

    /// <summary>Drop: moved roots join the section under them; a click without movement finishes the selection change.</summary>
    public void EndMove()
    {
        var session = move ?? throw NoGesture("move");
        move = null;
        if (session.HasMoved)
        {
            foreach (var rootId in session.RootIds.Where(Document.ContainsObject))
            {
                Sections.AutoParent(rootId);
            }

            CommitAndNotify(DiagramEditorChanges.Content);
            return;
        }

        if (session.ClickAction == MoveClickAction.SelectOnly && Document.ContainsObject(session.ClickedId))
        {
            selection.Clear();
            selection.Add(session.ClickedId);
        }
        else if (session.ClickAction == MoveClickAction.Deselect)
        {
            selection.Remove(session.ClickedId);
        }

        PruneSelection();
        Notify(DiagramEditorChanges.Selection);
    }

    public void CancelMove()
    {
        _ = move ?? throw NoGesture("move");
        RestoreMoveOrigins();
        move = null;
        Notify(DiagramEditorChanges.Content);
    }

    private MoveClickAction PressSelection(string objectId, bool toggleModifier)
    {
        if (toggleModifier)
        {
            return selection.Add(objectId) ? MoveClickAction.None : MoveClickAction.Deselect;
        }

        if (!selection.Contains(objectId))
        {
            selection.Clear();
            selection.Add(objectId);
            return MoveClickAction.None;
        }

        return selection.Count > 1 ? MoveClickAction.SelectOnly : MoveClickAction.None;
    }

    // Returns false when the nodes already sit at the offset, so callers can skip notifying an unchanged drawing.
    private bool MoveTo(MoveSession session, double dx, double dy)
    {
        var offset = new GeoPoint(dx, dy);
        if (offset == session.Offset)
        {
            return false;
        }

        foreach (var (id, origin) in session.Origins)
        {
            if (Document.FindNode(id) is { } node)
            {
                Document.ReplaceNode(node.WithPosition(origin.X + dx, origin.Y + dy));
            }
        }

        foreach (var (id, origin) in session.WireOrigins)
        {
            if (Document.FindWire(id) is not null)
            {
                Document.ReplaceWire(ShiftLooseEnds(origin, offset));
            }
        }

        session.Offset = offset;
        return true;
    }

    private string? DropTargetOf(MoveSession session)
    {
        var leadId = session.RootIds.Contains(session.ClickedId) ? session.ClickedId : session.RootIds.FirstOrDefault();
        var lead = leadId is null ? null : Document.FindNode(leadId);
        return lead is null ? null : Sections.SectionFor(lead, session.MovingIds)?.Id;
    }

    private void RestoreMoveOrigins()
    {
        if (move is not null)
        {
            MoveTo(move, 0, 0);
        }
    }

    private sealed class MoveSession(
        GeoPoint start,
        IReadOnlyList<string> rootIds,
        Dictionary<string, GeoPoint> origins,
        Dictionary<string, DiagramWire> wireOrigins,
        GeoRect rootBounds,
        string clickedId,
        MoveClickAction clickAction)
    {
        public GeoPoint Start { get; } = start;

        public IReadOnlyList<string> RootIds { get; } = rootIds;

        /// <summary>Original top-left of every moving node, roots and descendants.</summary>
        public IReadOnlyDictionary<string, GeoPoint> Origins { get; } = origins;

        public IReadOnlySet<string> MovingIds { get; } = origins.Keys.ToHashSet(StringComparer.Ordinal);

        /// <summary>Original record of every selected wire with a loose end; only those ends move.</summary>
        public IReadOnlyDictionary<string, DiagramWire> WireOrigins { get; } = wireOrigins;

        /// <summary>Union of the roots' original bounds and the moving loose ends; snapping aligns this box.</summary>
        public GeoRect RootBounds { get; } = rootBounds;

        public string ClickedId { get; } = clickedId;

        public MoveClickAction ClickAction { get; } = clickAction;

        public bool HasMoved { get; set; }

        /// <summary>Offset the moving nodes currently sit at from their origins.</summary>
        public GeoPoint Offset { get; set; }
    }
}
