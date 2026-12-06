using Microsoft.Graphics.Canvas.Geometry;

namespace CGrapher.App.Canvas;

/// <summary>Stroke styles of the scene (world widths) and the overlay (constant screen widths, like SVG non-scaling strokes).</summary>
internal sealed class CanvasStrokeStyles
{
    // The draft preview strokes at the overlay outline width, and its design dashes are 5 px with 4 px gaps.
    private const float DraftDashPixels = 5;
    private const float DraftGapPixels = 4;

    // Dash lengths are multiples of the stroke width, as Win2D expects.
    private static readonly float[] wireDashes = [3, 2.5f];
    private static readonly float[] selectionBoxDashes = [4, 3];
    private static readonly float[] linkDashes = [3, 2];
    private static readonly float[] draftDashes = [DraftDashPixels / CanvasRenderer.OutlineWidth, DraftGapPixels / CanvasRenderer.OutlineWidth];

    /// <summary>Round caps and joins, used by wires, halos and arrowheads.</summary>
    public CanvasStrokeStyle Round { get; } = CreateRound(null);

    /// <summary>The design's dashed wire: dashes of three widths, gaps of two and a half.</summary>
    public CanvasStrokeStyle RoundDashed { get; } = CreateRound(wireDashes);

    /// <summary>Solid stroke whose width stays in screen DIPs at every zoom.</summary>
    public CanvasStrokeStyle Screen { get; } = CreateScreen(null);

    /// <summary>The dashed multi-selection box (4 px dashes, 3 px gaps at 1 px).</summary>
    public CanvasStrokeStyle ScreenSelectionBox { get; } = CreateScreen(selectionBoxDashes);

    /// <summary>The dashed wire preview (6 px dashes, 4 px gaps at 2 px).</summary>
    public CanvasStrokeStyle ScreenLink { get; } = CreateScreen(linkDashes);

    /// <summary>The dashed draw preview (5 px dashes, 4 px gaps at 1.5 px).</summary>
    public CanvasStrokeStyle ScreenDraft { get; } = CreateScreen(draftDashes);

    /// <summary>The dashed wire style with its pattern advanced by a distance in stroke widths, for a piece cut from a longer route.</summary>
    public CanvasStrokeStyle RoundDashedFrom(double offsetInWidths)
    {
        var style = CreateRound(wireDashes);
        style.DashOffset = (float)(offsetInWidths % wireDashes.Sum());
        return style;
    }

    private static CanvasStrokeStyle CreateRound(float[]? dashes)
    {
        var style = new CanvasStrokeStyle
        {
            StartCap = CanvasCapStyle.Round,
            EndCap = CanvasCapStyle.Round,
            DashCap = CanvasCapStyle.Round,
            LineJoin = CanvasLineJoin.Round,
        };

        if (dashes is not null)
        {
            style.CustomDashStyle = dashes;
        }

        return style;
    }

    private static CanvasStrokeStyle CreateScreen(float[]? dashes)
    {
        var style = new CanvasStrokeStyle { TransformBehavior = CanvasStrokeTransformBehavior.Fixed };
        if (dashes is not null)
        {
            style.CustomDashStyle = dashes;
        }

        return style;
    }
}
