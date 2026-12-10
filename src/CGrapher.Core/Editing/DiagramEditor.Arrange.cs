using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    /// <summary>Nudge distance of a plain arrow key.</summary>
    public const double NudgeStep = 1;

    /// <summary>Nudge distance with Shift held (half the dot grid).</summary>
    public const double NudgeLargeStep = 10;

    /// <summary>Idle time after the last nudge before the UI should call <see cref="CompleteNudge"/>.</summary>
    public const int NudgeCommitDelayMs = 400;

    /// <summary>Lines up two or more selection roots against their common bounds, carrying contents along.</summary>
    public void Align(DiagramEditorAlignMode mode)
    {
        SettleLiveEdits();
        var roots = SelectionRoots;
        if (roots.Count < 2)
        {
            return;
        }

        var bounds = GeoRect.Union(roots.Select(root => root.Bounds))!.Value;
        foreach (var subtree in Sections.Subtrees(roots))
        {
            var root = subtree[0];
            var target = AlignedPosition(root, bounds, mode);
            TranslateNodes(subtree, target.X - root.X, target.Y - root.Y);
        }

        foreach (var root in roots)
        {
            Sections.AutoParent(root.Id);
        }

        CommitAndNotify(DiagramEditorChanges.Content);
    }

    /// <summary>Moves the selection roots and the loose ends of the selected wires live as a pending edit; the burst is recorded by <see cref="CompleteNudge"/> or before the next commit.</summary>
    public void Nudge(double dx, double dy)
    {
        if (!double.IsFinite(dx) || !double.IsFinite(dy))
        {
            throw new ArgumentOutOfRangeException(nameof(dx), "Nudge offsets must be finite.");
        }

        var roots = SelectionRoots;
        if (roots.Count == 0 && !SelectedWires.Any(HasLooseEnd))
        {
            return;
        }

        // No targets, so a burst stays one step even when the selection changes during it.
        var pending = ContinuePendingEdit(PendingEditKind.Nudge, []);
        TranslateNodes(Sections.WithDescendants(roots), dx, dy);

        // Read after the pending edit settled, so a wire restored from an interrupted move is not overwritten.
        foreach (var wire in SelectedWires.Where(HasLooseEnd))
        {
            Document.ReplaceWire(ShiftLooseEnds(wire, new GeoPoint(dx, dy)));
        }

        pending.ReparentIds.UnionWith(roots.Select(root => root.Id));
        Notify(DiagramEditorChanges.Content | DiagramEditorChanges.Commands);
    }

    /// <summary>Settles a burst of nudges: updates section membership and records one undo step; other pending edits are left alone.</summary>
    public void CompleteNudge()
    {
        if (pendingEdit is not { Kind: PendingEditKind.Nudge })
        {
            return;
        }

        CompletePendingEdit();
    }

    public void BringToFront() => Reorder(true);

    public void SendToBack() => Reorder(false);

    /// <summary>Wraps the selection roots in a new gray section padded around them and selects it; null when nothing is selected or it would nest too deep.</summary>
    public DiagramNode? WrapInSection()
    {
        SettleLiveEdits();
        var roots = SelectionRoots;
        var parents = roots.Select(root => root.ParentId).Distinct().ToArray();
        var parentId = parents.Length == 1 ? parents[0] : null;
        if (roots.Count == 0 || !Sections.CanWrap(parentId, roots))
        {
            return null;
        }

        var content = GeoRect.Union(roots.Select(root => root.Bounds))!.Value;
        var x = Snap(content.X - SectionMetrics.WrapPadding);
        var y = Snap(content.Y - SectionMetrics.WrapHeaderFor(settings.TextMetrics));
        var bounds = new GeoRect(x, y, Snap(content.Right + SectionMetrics.WrapPadding) - x, Snap(content.Bottom + SectionMetrics.WrapPadding) - y);
        var section = CreateNode(DiagramNodeKind.Section, bounds, DiagramColor.Gray).WithParent(parentId);
        Document.AddNode(section);
        foreach (var root in roots)
        {
            Document.ReplaceNode(Document.GetNode(root.Id).WithParent(section.Id));
        }

        selection.Clear();
        selection.Add(section.Id);
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
        return section;
    }

    /// <summary>Removes the selected sections but keeps their contents, handing them to the outer section.</summary>
    public void RemoveSections()
    {
        SettleLiveEdits();
        var sectionIds = SelectedNodes.Where(node => node.IsSection).Select(node => node.Id).ToArray();
        if (sectionIds.Length == 0)
        {
            return;
        }

        foreach (var sectionId in sectionIds)
        {
            var outerId = Document.GetNode(sectionId).ParentId;
            foreach (var child in Document.Nodes.Where(node => node.ParentId == sectionId).ToArray())
            {
                Document.ReplaceNode(child.WithParent(outerId));
            }
        }

        Sections.RemoveNodes(sectionIds);
        PruneSelection();
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
    }

    private static GeoPoint AlignedPosition(DiagramNode node, GeoRect bounds, DiagramEditorAlignMode mode) => mode switch
    {
        DiagramEditorAlignMode.Left => new GeoPoint(bounds.X, node.Y),
        DiagramEditorAlignMode.HorizontalCenter => new GeoPoint(bounds.X + (bounds.Width / 2) - (node.Width / 2), node.Y),
        DiagramEditorAlignMode.Right => new GeoPoint(bounds.X + bounds.Width - node.Width, node.Y),
        DiagramEditorAlignMode.Top => new GeoPoint(node.X, bounds.Y),
        DiagramEditorAlignMode.VerticalMiddle => new GeoPoint(node.X, bounds.Y + (bounds.Height / 2) - (node.Height / 2)),
        DiagramEditorAlignMode.Bottom => new GeoPoint(node.X, bounds.Y + bounds.Height - node.Height),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown align mode."),
    };

    private void Reorder(bool toFront)
    {
        SettleLiveEdits();
        var selected = SelectedNodes;
        if (selected.Count == 0)
        {
            return;
        }

        var rest = Document.Nodes.Where(node => !selection.Contains(node.Id)).ToArray();
        Document.SetNodes(toFront ? rest.Concat(selected).ToArray() : selected.Concat(rest).ToArray());
        CommitAndNotify(DiagramEditorChanges.Content);
    }
}
