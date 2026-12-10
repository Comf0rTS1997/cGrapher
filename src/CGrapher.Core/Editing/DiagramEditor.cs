using System.ComponentModel;
using CGrapher.Core.Geometry;
using CGrapher.Core.History;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Sections;
using CGrapher.Core.Serialization;
using CGrapher.Core.Settings;
using CGrapher.Core.Snapping;
using CGrapher.Core.Spatial;

namespace CGrapher.Core.Editing;

/// <summary>Editing session for one open document: content, selection, history, clipboard and every edit operation.</summary>
public sealed partial class DiagramEditor
{
    private readonly EditorSettings settings;
    private readonly DiagramFileSerializer serializer;
    private readonly HashSet<string> selection = new(StringComparer.Ordinal);
    private readonly HistoryStack history;

    public DiagramEditor(EditorSettings settings, DiagramFileSerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(serializer);
        this.settings = settings;
        this.serializer = serializer;
        Document = new DiagramDocument();
        Sections = new SectionHierarchy(Document);
        Spatial = new SpatialIndex(Document);
        Spatial.UseTextMetrics(settings.TextMetrics);
        HitTester = new HitTester(Document, Sections, Spatial);
        history = new HistoryStack(HistorySnapshot.Capture(Document));
        settings.PropertyChanged += OnSettingsChanged;
    }

    /// <summary>Single change notification for the UI; flags say what to refresh.</summary>
    public event EventHandler<DiagramEditorChangedEventArgs>? Changed;

    /// <summary>The edited document; the instance stays the same across New and Load.</summary>
    public DiagramDocument Document { get; }

    public SectionHierarchy Sections { get; }

    public HitTester HitTester { get; }

    /// <summary>Node and wire bounds by area plus routed wire geometry, kept current with the document.</summary>
    public SpatialIndex Spatial { get; }

    public EditorSettings Settings => settings;

    public bool CanUndo => history.CanUndo || pendingEdit is not null;

    /// <summary>False while an edit is pending, because recording it clears the redo steps.</summary>
    public bool CanRedo => history.CanRedo && pendingEdit is null;

    /// <summary>True when the content differs from the last saved or loaded state.</summary>
    public bool IsDirty => history.IsDirty || pendingEdit is not null;

    /// <summary>Fill colour given to the next drawn shape; follows the last colour applied to a shape.</summary>
    public DiagramColor LastNodeColor { get; private set; } = DiagramColor.Blue;

    /// <summary>True while a move, resize, draw or marquee gesture is in progress; any other command ends it first.</summary>
    public bool IsGestureActive => move is not null || resize is not null || draw is not null || marqueeBase is not null;

    /// <summary>Bounds of all nodes and wire routes, or null for an empty document.</summary>
    public GeoRect? ContentBounds => GeoRect.Union(Document.Nodes.Select(node => node.Bounds).Concat(Spatial.Wires.Select(entry => entry.RouteBounds)));

    /// <summary>Bounds of the selected nodes and wire routes, falling back to the whole content when nothing is selected.</summary>
    public GeoRect? FitSelectionBounds
    {
        get
        {
            var wires = selection.Select(Spatial.FindWire).OfType<SpatialWireEntry>().Select(entry => entry.RouteBounds);
            return GeoRect.Union(SelectedNodes.Select(node => node.Bounds).Concat(wires)) ?? ContentBounds;
        }
    }

    /// <summary>Advances with every Content or Document change notification, so caches built from the content know when to rebuild.</summary>
    internal int ContentRevision { get; private set; }

    /// <summary>Advances with every Selection change notification, so views can tell a changed selection without comparing it.</summary>
    public int SelectionRevision { get; private set; }

    public WireGeometry GetWireGeometry(DiagramWire wire) => WireRouter.Build(Document, wire);

    public void Undo()
    {
        SettleLiveEdits();
        if (history.Undo() is { } snapshot)
        {
            Restore(snapshot);
        }

        Notify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection | DiagramEditorChanges.Commands);
    }

    public void Redo()
    {
        SettleLiveEdits();
        if (history.Redo() is { } snapshot)
        {
            Restore(snapshot);
        }

        Notify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection | DiagramEditorChanges.Commands);
    }

    private void Restore(HistorySnapshot snapshot)
    {
        Document.SetNodes(snapshot.Nodes);
        Document.SetWires(snapshot.Wires);
        PruneSelection();
    }

    /// <summary>Records the current content, a pending edit included, as one undo step; a no-op when nothing changed.</summary>
    private void Commit()
    {
        ApplyPendingEdit();
        history.Commit(HistorySnapshot.Capture(Document, history.Current));
    }

    private void CommitAndNotify(DiagramEditorChanges changes)
    {
        Commit();
        Notify(changes | DiagramEditorChanges.Commands);
    }

    private void Notify(DiagramEditorChanges changes)
    {
        if ((changes & (DiagramEditorChanges.Content | DiagramEditorChanges.Document)) != 0)
        {
            ContentRevision++;
        }

        if ((changes & DiagramEditorChanges.Selection) != 0)
        {
            SelectionRevision++;
        }

        Changed?.Invoke(this, new DiagramEditorChangedEventArgs(changes));
    }

    private double Snap(double value) => SnapGrid.Snap(value, settings.SnapToGrid);

    // Label chips are filed at their measured size, so a new default font must reach the index.
    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(EditorSettings.DefaultFontFamily) or nameof(EditorSettings.DefaultFontSize))
        {
            Spatial.UseTextMetrics(settings.TextMetrics);
        }
    }

    private void PruneSelection() => selection.RemoveWhere(id => !Document.ContainsObject(id));

    private void TranslateWithDescendants(string rootId, double dx, double dy) =>
        TranslateNodes(Sections.WithDescendants([Document.GetNode(rootId)]), dx, dy);

    // Each node is re-read by id, so records captured before a gesture was interrupted cannot overwrite the restored ones.
    private void TranslateNodes(IEnumerable<DiagramNode> nodes, double dx, double dy)
    {
        if (dx == 0 && dy == 0)
        {
            return;
        }

        foreach (var node in nodes)
        {
            Document.ReplaceNode(Document.GetNode(node.Id).Translate(dx, dy));
        }
    }

    private void ReparentAfterGeometryChange(string nodeId)
    {
        if (Document.GetNode(nodeId).IsSection)
        {
            Sections.AdoptInto(nodeId);
            return;
        }

        Sections.AutoParent(nodeId);
    }

    private static double MinSizeOf(DiagramNodeKind kind) =>
        kind == DiagramNodeKind.Section ? SectionMetrics.MinSize : ShapeMetrics.MinNodeSize;
}
