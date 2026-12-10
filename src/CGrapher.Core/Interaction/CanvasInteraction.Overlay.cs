using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Interaction;

public sealed partial class CanvasInteraction
{
    /// <summary>Builds the overlay for the current state and zoom; call once per redraw.</summary>
    public CanvasOverlay GetOverlay()
    {
        var overlay = new CanvasOverlayBuilder(camera.Zoom);

        // Read-only keeps the selection but shows nothing of it, nor any hover or handle feedback.
        if (IsReadOnly)
        {
            return overlay.Build();
        }

        var nodes = SelectedOf(editor.Document.FindNode);
        overlay.AddSelection(nodes, camera.VisibleWorldBounds);
        AddSelectionHandles(overlay, nodes, SelectedOf(editor.Document.FindWire));
        AddHoverPorts(overlay);
        if (pending is not null)
        {
            overlay.SetPending(pending.Geometry.Path, pending.DropPoint);
        }

        if (hoverWireId is not null && (gesture?.IsPassive ?? true))
        {
            overlay.SetHoverWire(hoverWireId);
        }

        gesture?.AddOverlay(overlay);
        overlay.SetEditing(editingObjectId);
        return overlay.Build();
    }

    // Looked up by id rather than by scanning the document, so a large selection of a large diagram stays cheap every frame.
    private T[] SelectedOf<T>(Func<string, T?> find)
        where T : class => editor.SelectedIds.Select(find).OfType<T>().ToArray();

    // Handles exist only for a lone selected node under the select tool or a lone selected wire under the select and wire tools, and only while idle (or resizing).
    private void AddSelectionHandles(CanvasOverlayBuilder overlay, IReadOnlyList<DiagramNode> nodes, IReadOnlyList<DiagramWire> wires)
    {
        if (Tool is not (EditorTool.Select or EditorTool.Wire))
        {
            return;
        }

        if (Tool == EditorTool.Select && nodes.Count == 1 && wires.Count == 0 && (gesture?.ShowsCornerHandles ?? true))
        {
            overlay.AddCornerHandles(nodes[0]);
        }

        if (wires.Count == 1 && nodes.Count == 0 && (gesture?.IsPassive ?? true))
        {
            overlay.AddWireEnds(WireRouter.ResolveTerminals(editor.Document, wires[0]));
        }
    }

    private void AddHoverPorts(CanvasOverlayBuilder overlay)
    {
        if (hoverNodeId is null || editingObjectId is not null || !(gesture?.IsPassive ?? true))
        {
            return;
        }

        if (editor.Document.FindNode(hoverNodeId) is { } node)
        {
            overlay.AddPorts(node, hoverPort);
        }
    }
}
