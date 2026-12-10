using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    /// <summary>World offset added per consecutive paste so copies do not stack exactly.</summary>
    public const double PasteOffset = 24;

    private ClipboardContent? clipboard;
    private int pasteCount;

    public bool CanPaste => clipboard is not null;

    /// <summary>True when Copy would capture something: any selected node, or a selected wire with no attached end.</summary>
    public bool CanCopy => selection.Any(id => Document.FindNode(id) is not null || Document.FindWire(id) is { IsFree: true });

    /// <summary>Copies the selection roots with their contents, the wires fully inside the copy and the selected free wires.</summary>
    public void Copy()
    {
        InterruptGesture();
        if (CaptureSelection() is not { } content)
        {
            return;
        }

        clipboard = content;
        pasteCount = 0;
        Notify(DiagramEditorChanges.Commands);
    }

    public void Cut()
    {
        SettleLiveEdits();
        Copy();
        DeleteSelection();
    }

    /// <summary>Pastes with a growing offset, fresh ids and remapped parents and wire ends; selects the pasted roots and the wires that were selected.</summary>
    public void Paste()
    {
        SettleLiveEdits();
        if (clipboard is null)
        {
            return;
        }

        pasteCount++;
        var offset = PasteOffset * pasteCount;
        PasteContent(clipboard, new GeoPoint(offset, offset));
    }

    /// <summary>Pastes centred on the point, snapped to the grid, so a context menu paste lands where it was asked for, inside a section there too.</summary>
    public void PasteAt(GeoPoint center)
    {
        SettleLiveEdits();
        if (clipboard is null || BoundsOf(clipboard) is not { } bounds)
        {
            return;
        }

        var shift = center - bounds.Center;
        PasteContent(clipboard, new GeoPoint(Snap(shift.X), Snap(shift.Y)));
    }

    /// <summary>Copy and paste in one step without touching the clipboard.</summary>
    public void Duplicate()
    {
        SettleLiveEdits();
        if (CaptureSelection() is { } content)
        {
            PasteContent(content, new GeoPoint(PasteOffset, PasteOffset));
        }
    }

    private ClipboardContent? CaptureSelection()
    {
        var nodes = Sections.WithDescendants(Sections.SelectionRoots(selection));
        var ids = nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var wires = Document.Wires.Where(wire => IsCopied(wire, ids)).ToArray();
        if (nodes.Count == 0 && wires.Length == 0)
        {
            return null;
        }

        var selectedWireIds = wires.Select(wire => wire.Id).Where(selection.Contains).ToHashSet(StringComparer.Ordinal);
        var images = nodes
            .Select(node => node.ImageId)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(id => id, id => Document.Images[id], StringComparer.Ordinal);
        return new ClipboardContent(nodes, wires, selectedWireIds, images);
    }

    // An unselected wire comes along only when it hangs on the copied nodes; a selected one also when it is free.
    private bool IsCopied(DiagramWire wire, IReadOnlySet<string> nodeIds)
    {
        if (!IsInside(wire.From, nodeIds) || !IsInside(wire.To, nodeIds))
        {
            return false;
        }

        return selection.Contains(wire.Id) || !wire.IsFree;
    }

    private void PasteContent(ClipboardContent content, GeoPoint offset)
    {
        var imageIds = ImportImages(content.Images);
        var nodeIds = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var node in content.Nodes)
        {
            nodeIds.Add(node.Id, Document.NextNodeId());
        }

        var roots = new List<string>();
        foreach (var node in content.Nodes)
        {
            var parentId = node.ParentId is { } oldParent && nodeIds.TryGetValue(oldParent, out var newParent) ? newParent : null;
            var imageId = node.ImageId is null ? null : imageIds[node.ImageId];
            Document.AddNode((node with
            {
                Id = nodeIds[node.Id],
                ParentId = parentId,
            }).Translate(offset.X, offset.Y).WithImage(imageId, node.ImageMode));
            if (parentId is null)
            {
                roots.Add(nodeIds[node.Id]);
            }
        }

        roots.ForEach(Sections.AutoParent);
        var selectedWires = new List<string>();
        foreach (var wire in content.Wires)
        {
            var id = Document.NextWireId();
            Document.AddWire(wire with
            {
                Id = id,
                From = RemapEnd(wire.From, nodeIds, offset),
                To = RemapEnd(wire.To, nodeIds, offset),
            });
            if (content.SelectedWireIds.Contains(wire.Id))
            {
                selectedWires.Add(id);
            }
        }

        selection.Clear();
        selection.UnionWith(roots);
        selection.UnionWith(selectedWires);
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
    }

    // Free wires stand alone like shapes and count; wires hanging on the copied nodes follow those nodes.
    private static GeoRect? BoundsOf(ClipboardContent content) => GeoRect.Union(
        content.Nodes.Select(node => node.Bounds).Concat(content.Wires.Where(wire => wire.IsFree).SelectMany(LooseEndBoxes)));

    // The clipboard may outlive the document it came from, so foreign images are re-added under new ids.
    private Dictionary<string, string> ImportImages(IReadOnlyDictionary<string, DiagramImage> images)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (id, image) in images)
        {
            if (Document.Images.TryGetValue(id, out var existing) && ReferenceEquals(existing, image))
            {
                map.Add(id, id);
                continue;
            }

            var copy = new DiagramImage(Document.NextImageId(), image.MimeType, image.Data.Span);
            Document.AddImage(copy);
            map.Add(id, copy.Id);
        }

        return map;
    }

    private static bool IsInside(DiagramWireEnd end, IReadOnlySet<string> nodeIds) =>
        end.AttachedNodeId is not { } nodeId || nodeIds.Contains(nodeId);

    private static DiagramWireEnd RemapEnd(DiagramWireEnd end, Dictionary<string, string> nodeIds, GeoPoint offset) => end switch
    {
        DiagramWireEnd.Attached attached => new DiagramWireEnd.Attached(nodeIds[attached.NodeId], attached.Side),
        DiagramWireEnd.Loose loose => new DiagramWireEnd.Loose(loose.Point + offset),
        _ => throw new InvalidOperationException($"Unsupported wire end {end.GetType().Name}."),
    };

    private sealed record ClipboardContent(
        IReadOnlyList<DiagramNode> Nodes,
        IReadOnlyList<DiagramWire> Wires,
        IReadOnlySet<string> SelectedWireIds,
        IReadOnlyDictionary<string, DiagramImage> Images);
}
