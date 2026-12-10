using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    private HashSet<string>? marqueeBase;

    /// <summary>Selected node and wire ids.</summary>
    public IReadOnlySet<string> SelectedIds => selection;

    /// <summary>Selected nodes in z-order.</summary>
    public IReadOnlyList<DiagramNode> SelectedNodes => Document.Nodes.Where(node => selection.Contains(node.Id)).ToArray();

    /// <summary>Selected wires in z-order.</summary>
    public IReadOnlyList<DiagramWire> SelectedWires => Document.Wires.Where(wire => selection.Contains(wire.Id)).ToArray();

    /// <summary>Selected nodes without a selected ancestor section.</summary>
    public IReadOnlyList<DiagramNode> SelectionRoots => Sections.SelectionRoots(selection);

    public void Select(string id) => Select([id]);

    /// <summary>Replaces the selection.</summary>
    public void Select(IEnumerable<string> ids)
    {
        var validated = ValidateIds(ids);
        selection.Clear();
        selection.UnionWith(validated);
        Notify(DiagramEditorChanges.Selection);
    }

    public void AddToSelection(IEnumerable<string> ids)
    {
        selection.UnionWith(ValidateIds(ids));
        Notify(DiagramEditorChanges.Selection);
    }

    /// <summary>Adds the object to the selection or removes it when already selected (Shift/Ctrl click).</summary>
    public void ToggleSelection(string id)
    {
        RequireObject(id);
        if (!selection.Remove(id))
        {
            selection.Add(id);
        }

        Notify(DiagramEditorChanges.Selection);
    }

    /// <summary>Selects every node and wire.</summary>
    public void SelectAll() => Select(Document.Nodes.Select(node => node.Id).Concat(Document.Wires.Select(wire => wire.Id)));

    public void ClearSelection()
    {
        selection.Clear();
        Notify(DiagramEditorChanges.Selection);
    }

    /// <summary>Starts a marquee; without additive the current selection is cleared first.</summary>
    public void BeginMarquee(bool additive)
    {
        EnsureNoGesture();
        if (!additive)
        {
            selection.Clear();
        }

        marqueeBase = new HashSet<string>(selection, StringComparer.Ordinal);
        Notify(DiagramEditorChanges.Selection);
    }

    /// <summary>Selection becomes the starting selection plus every node and wire the world rectangle catches.</summary>
    public void UpdateMarquee(GeoRect marquee)
    {
        var baseIds = marqueeBase ?? throw NoGesture("marquee");
        selection.Clear();
        selection.UnionWith(baseIds.Where(Document.ContainsObject));
        selection.UnionWith(HitTester.NodesInMarquee(marquee).Select(node => node.Id));
        selection.UnionWith(HitTester.WiresInMarquee(marquee).Select(wire => wire.Id));
        Notify(DiagramEditorChanges.Selection);
    }

    public void EndMarquee()
    {
        _ = marqueeBase ?? throw NoGesture("marquee");
        marqueeBase = null;
    }

    private string[] ValidateIds(IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var array = ids.ToArray();
        foreach (var id in array)
        {
            RequireObject(id);
        }

        return array;
    }

    private void RequireObject(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!Document.ContainsObject(id))
        {
            throw new ArgumentException($"No node or wire with id '{id}' exists.", nameof(id));
        }
    }

    // Text formatting applies to shapes and wires; section names have no text style.
    private IReadOnlyList<DiagramNode> SelectedTextNodes => SelectedNodes.Where(node => !node.IsSection).ToArray();
}
