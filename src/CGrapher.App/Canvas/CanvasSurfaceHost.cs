using CGrapher.Core.Interaction;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Canvas;

/// <summary>Panel behind the drawing surface that owns the pointer cursor, so the floating overlays keep their own.</summary>
public sealed partial class CanvasSurfaceHost : Grid
{
    private readonly Dictionary<CanvasCursor, InputCursor> cursors = new();

    public void SetCursor(CanvasCursor cursor)
    {
        if (!cursors.TryGetValue(cursor, out var inputCursor))
        {
            inputCursor = InputSystemCursor.Create(ShapeFor(cursor));
            cursors[cursor] = inputCursor;
        }

        ProtectedCursor = inputCursor;
    }

    // Windows has no open or closed hand cursor, so panning shows the hand and dragging the four-way arrow.
    private static InputSystemCursorShape ShapeFor(CanvasCursor cursor) => cursor switch
    {
        CanvasCursor.Default => InputSystemCursorShape.Arrow,
        CanvasCursor.Move => InputSystemCursorShape.SizeAll,
        CanvasCursor.Crosshair => InputSystemCursorShape.Cross,
        CanvasCursor.Grab => InputSystemCursorShape.Hand,
        CanvasCursor.Grabbing => InputSystemCursorShape.SizeAll,
        CanvasCursor.ResizeNorthwestSoutheast => InputSystemCursorShape.SizeNorthwestSoutheast,
        CanvasCursor.ResizeNortheastSouthwest => InputSystemCursorShape.SizeNortheastSouthwest,
        CanvasCursor.ResizeWestEast => InputSystemCursorShape.SizeWestEast,
        CanvasCursor.ResizeNorthSouth => InputSystemCursorShape.SizeNorthSouth,
        CanvasCursor.Hand => InputSystemCursorShape.Hand,
        _ => throw new ArgumentOutOfRangeException(nameof(cursor), cursor, "Unknown canvas cursor."),
    };
}
