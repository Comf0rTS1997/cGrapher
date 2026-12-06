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

    /// <summary>Copies the selection roots with their contents and the wires fully inside the copy.</summary>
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

    /// <summary>Pastes with a growing offset, fresh ids and remapped parents and wire ends; selects the pasted roots.</summary>
    public void Paste()
    {
        SettleLiveEdits();
        if (clipboard is null)
        {
            return;
        }

        pasteCount++;
        PasteContent(clipboard, PasteOffset * pasteCount);
    }

    /// <summary>Copy and paste in one step without touching the clipboard.</summary>
    public void Duplicate()
    {
        SettleLiveEdits();
        if (CaptureSelection() is { } content)
        {
            PasteContent(content, PasteOffset);
        }
    }

    private ClipboardContent? CaptureSelection()
    {
        var roots = Sections.SelectionRoots(selection);
        if (roots.Count == 0)
        {
            return null;
        }

        var nodes = Sections.WithDescendants(roots);
        var ids = nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var wires = Document.Wires
            .Where(wire => IsInside(wire.From, ids) && IsInside(wire.To, ids) && (wire.From.AttachedNodeId ?? wire.To.AttachedNodeId) is not null)
            .ToArray();
        var images = nodes
            .Select(node => node.ImageId)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(id => id, id => Document.Images[id], StringComparer.Ordinal);
        return new ClipboardContent(nodes, wires, images);
    }

    private void PasteContent(ClipboardContent content, double offset)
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
            }).Translate(offset, offset).WithImage(imageId, node.ImageMode));
            if (parentId is null)
            {
                roots.Add(nodeIds[node.Id]);
            }
        }

        roots.ForEach(Sections.AutoParent);
        foreach (var wire in content.Wires)
        {
            Document.AddWire(wire with
            {
                Id = Document.NextWireId(),
                From = RemapEnd(wire.From, nodeIds, offset),
                To = RemapEnd(wire.To, nodeIds, offset),
            });
        }

        selection.Clear();
        selection.UnionWith(roots);
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
    }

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

    private static DiagramWireEnd RemapEnd(DiagramWireEnd end, Dictionary<string, string> nodeIds, double offset) => end switch
    {
        DiagramWireEnd.Attached attached => new DiagramWireEnd.Attached(nodeIds[attached.NodeId], attached.Side),
        DiagramWireEnd.Loose loose => new DiagramWireEnd.Loose(loose.Point + new GeoPoint(offset, offset)),
        _ => throw new InvalidOperationException($"Unsupported wire end {end.GetType().Name}."),
    };

    private sealed record ClipboardContent(
        IReadOnlyList<DiagramNode> Nodes,
        IReadOnlyList<DiagramWire> Wires,
        IReadOnlyDictionary<string, DiagramImage> Images);
}
