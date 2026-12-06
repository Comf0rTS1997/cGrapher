using Microsoft.Graphics.Canvas.Text;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>Single-line chip text with its natural size; the layout can be narrowed so trimming applies.</summary>
internal sealed class CanvasTextChip : IDisposable
{
    private float fittedWidth;

    public CanvasTextChip(CanvasTextLayout layout)
    {
        Layout = layout;
        var bounds = layout.LayoutBounds;
        TextWidth = (float)bounds.Width;
        TextHeight = (float)bounds.Height;
        fittedWidth = (float)layout.RequestedSize.Width;
    }

    public CanvasTextLayout Layout { get; }

    /// <summary>Untrimmed text width, padding excluded.</summary>
    public float TextWidth { get; }

    public float TextHeight { get; }

    /// <summary>Limits the layout width so text wider than the chip ends in an ellipsis.</summary>
    public void FitWidth(float width)
    {
        if (width == fittedWidth)
        {
            return;
        }

        fittedWidth = width;
        Layout.RequestedSize = new Size(width, Layout.RequestedSize.Height);
    }

    public void Dispose() => Layout.Dispose();
}
