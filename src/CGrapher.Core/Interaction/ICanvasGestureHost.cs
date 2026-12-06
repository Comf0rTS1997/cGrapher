using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Follow-ups a finished gesture hands back to the canvas controller.</summary>
internal interface ICanvasGestureHost
{
    /// <summary>A draw gesture created the node: the tool returns to Select and the label opens for editing.</summary>
    void CompleteDraw(DiagramNode node);

    /// <summary>A new wire was dropped on empty canvas: keep it pending and show the shape picker.</summary>
    void OpenPicker(CanvasPendingLink link, GeoPoint screenPoint);
}
