using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Recognises double clicks from the press stream, so they work whatever gesture the first click started.</summary>
internal sealed class CanvasDoubleClickDetector(CanvasDoubleClickLimits limits)
{
    // The press a following press can pair with; a drag, a non-qualifying press or a completed pair clears it.
    private CanvasPointerInput? firstPress;
    private GeoPoint? heldAt;

    /// <summary>Records a press and judges whether it completes a double click; presses that cannot double click break the chain.</summary>
    public CanvasDoubleClickDecision Press(CanvasPointerInput input, bool canDoubleClick)
    {
        heldAt = input.Position;
        if (!canDoubleClick)
        {
            firstPress = null;
            return CanvasDoubleClickDecision.Unpaired(CanvasDoubleClickVerdict.Ineligible);
        }

        if (firstPress is not { } first)
        {
            firstPress = input;
            return CanvasDoubleClickDecision.Unpaired(CanvasDoubleClickVerdict.First);
        }

        // A third quick press starts a new pair instead of double clicking again.
        var decision = limits.Judge(first, input);
        firstPress = decision.IsDoubleClick ? null : input;
        return decision;
    }

    /// <summary>A held press that travels past the device's drag slop is a drag, which never starts a double click; returns true when that drops a pending press.</summary>
    public bool Move(CanvasPointerInput input)
    {
        if (firstPress is null || heldAt is not { } start || start.DistanceTo(input.Position) <= input.DragSlop)
        {
            return false;
        }

        firstPress = null;
        return true;
    }

    public void Release()
    {
        heldAt = null;
    }

    public void Reset()
    {
        firstPress = null;
        heldAt = null;
    }
}
