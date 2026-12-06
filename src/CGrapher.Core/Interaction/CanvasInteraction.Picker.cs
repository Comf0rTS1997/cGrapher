using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

public sealed partial class CanvasInteraction
{
    /// <summary>Picker choice: a new node of the kind whose facing port sits on the drop point; its label opens for editing.</summary>
    public void CompletePicker(DiagramNodeKind kind)
    {
        CompletePickerWithShape(kind);
        Publish();
    }

    /// <summary>"No shape": the new wire keeps a loose end at the drop point.</summary>
    public void CompletePickerLooseEnd()
    {
        CompletePickerWithLooseEnd();
        Publish();
    }

    /// <summary>Dismisses the picker without adding anything; a no-op when it is not open.</summary>
    public void CancelPicker()
    {
        ClosePicker();
        Publish();
    }

    void ICanvasGestureHost.OpenPicker(CanvasPendingLink link, GeoPoint screenPoint)
    {
        pending = link;
        ShapePickerRequested?.Invoke(this, new CanvasPickerRequestedEventArgs(screenPoint, link.DropPoint));
        Invalidate();
    }

    private void CompletePickerWithShape(DiagramNodeKind kind)
    {
        if (kind == DiagramNodeKind.Section)
        {
            throw new ArgumentException("A wire cannot end in a section.", nameof(kind));
        }

        if (TakePending() is { } link)
        {
            RequestLabelEdit(editor.AddWireWithNewNode(link.From, link.DropPoint, kind).Id);
        }
    }

    private void CompletePickerWithLooseEnd()
    {
        if (TakePending() is { } link)
        {
            editor.AddWireWithLooseEnd(link.From, link.DropPoint);
        }
    }

    /// <summary>Closes the picker and returns its link, or null when the source node was removed meanwhile.</summary>
    private CanvasPendingLink? TakePending()
    {
        var link = pending ?? throw new InvalidOperationException("The shape picker is not open.");
        ClosePicker();
        return editor.Document.FindNode(link.From.NodeId) is null ? null : link;
    }

    private void ClosePicker()
    {
        if (pending is null)
        {
            return;
        }

        pending = null;
        ShapePickerClosed?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }
}
