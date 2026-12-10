using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Interaction;

public sealed partial class CanvasInteraction
{
    // Ctrl shortcuts owned by window-level accelerators (undo/redo, clipboard, files, export, settings).
    private static readonly HashSet<CanvasKey> windowControlKeys =
    [
        CanvasKey.Z, CanvasKey.Y, CanvasKey.X, CanvasKey.C, CanvasKey.V, CanvasKey.D, CanvasKey.N, CanvasKey.O, CanvasKey.S, CanvasKey.E, CanvasKey.Comma,
    ];

    /// <summary>Key pressed while the canvas has focus; false means the key is left to the window (or the system).</summary>
    public bool KeyDown(CanvasKey key, CanvasModifiers modifiers)
    {
        var handled = HandleKeyDown(key, modifiers);
        Publish();
        return handled;
    }

    /// <summary>Only Space is tracked on release: it ends the held pan mode.</summary>
    public bool KeyUp(CanvasKey key)
    {
        if (key != CanvasKey.Space)
        {
            return false;
        }

        SetSpaceHeld(false);
        Publish();
        return true;
    }

    /// <summary>The canvas lost keyboard focus, so a held Space can no longer be released here.</summary>
    public void FocusLost()
    {
        SetSpaceHeld(false);
        Publish();
    }

    private static bool IsWindowShortcut(CanvasKey key, CanvasModifiers modifiers) =>
        key == CanvasKey.Delete || (modifiers.HasFlag(CanvasModifiers.Control) && windowControlKeys.Contains(key));

    private static DiagramNodeKind? PickerShapeFor(CanvasKey key)
    {
        if (!CanvasKeys.IsLetter(key) || EditorTools.FromShortcut(CanvasKeys.Letter(key)) is not { } tool)
        {
            return null;
        }

        var kind = EditorTools.Get(tool).NodeKind;
        return kind == DiagramNodeKind.Section ? null : kind;
    }

    private bool HandleKeyDown(CanvasKey key, CanvasModifiers modifiers)
    {
        if (pending is not null)
        {
            HandlePickerKey(key);
            return true;
        }

        if (key == CanvasKey.Space)
        {
            SetSpaceHeld(true);
            return true;
        }

        if (IsReadOnly)
        {
            return HandleReadOnlyKey(key, modifiers);
        }

        if (IsWindowShortcut(key, modifiers))
        {
            return false;
        }

        // While dragging only Escape acts; other keys are swallowed so they cannot edit mid-gesture.
        if (LiveGesture() is not null)
        {
            if (key == CanvasKey.Escape)
            {
                CancelGesture();
            }

            return true;
        }

        return modifiers.HasFlag(CanvasModifiers.Control) ? HandleControlKey(key, modifiers) : HandlePlainKey(key, modifiers);
    }

    private void HandlePickerKey(CanvasKey key)
    {
        if (key == CanvasKey.Escape)
        {
            ClosePicker();
        }
        else if (key == CanvasKey.Enter)
        {
            CompletePickerWithLooseEnd();
        }
        else if (PickerShapeFor(key) is { } kind)
        {
            CompletePickerWithShape(kind);
        }
    }

    private bool HandlePlainKey(CanvasKey key, CanvasModifiers modifiers)
    {
        var shift = modifiers.HasFlag(CanvasModifiers.Shift);
        switch (key)
        {
            case CanvasKey.Back:
                editor.DeleteSelection();
                return true;
            case CanvasKey.Escape:
                ResetToolOrSelection();
                return true;
            case CanvasKey.Enter or CanvasKey.F2:
                return TryEditSelectedLabel();
            case CanvasKey.Left or CanvasKey.Right or CanvasKey.Up or CanvasKey.Down:
                Nudge(key, shift);
                return true;
            case CanvasKey.Number1 when shift:
                viewState.RequestFit();
                return true;
            case CanvasKey.Number2 when shift:
                viewState.RequestFitSelection();
                return true;
            case CanvasKey.M:
                settings.MinimapVisible = !settings.MinimapVisible;
                return true;
            default:
                return TrySelectTool(key, modifiers);
        }
    }

    private bool HandleControlKey(CanvasKey key, CanvasModifiers modifiers)
    {
        switch (key)
        {
            case CanvasKey.G when modifiers.HasFlag(CanvasModifiers.Shift):
                editor.RemoveSections();
                return true;
            case CanvasKey.G:
                editor.WrapInSection();
                return true;
            case CanvasKey.A:
                editor.SelectAll();
                return true;
            case CanvasKey.B or CanvasKey.I or CanvasKey.U:
                editor.ToggleTextFormat(FormatFor(key));
                return true;
            case CanvasKey.CloseBracket:
                editor.BringToFront();
                return true;
            case CanvasKey.OpenBracket:
                editor.SendToBack();
                return true;
            default:
                return TryZoomKey(key);
        }
    }

    // Ctrl with plus, minus or zero zooms in, out or back to 100 %.
    private bool TryZoomKey(CanvasKey key)
    {
        switch (key)
        {
            case CanvasKey.Plus or CanvasKey.Add:
                viewState.RequestZoomIn();
                return true;
            case CanvasKey.Minus or CanvasKey.Subtract:
                viewState.RequestZoomOut();
                return true;
            case CanvasKey.Number0 or CanvasKey.NumberPad0:
                viewState.RequestReset();
                return true;
            default:
                return false;
        }
    }

    private static DiagramEditorTextFormat FormatFor(CanvasKey key) => key switch
    {
        CanvasKey.B => DiagramEditorTextFormat.Bold,
        CanvasKey.I => DiagramEditorTextFormat.Italic,
        _ => DiagramEditorTextFormat.Underline,
    };

    private void ResetToolOrSelection()
    {
        if (Tool != EditorTool.Select)
        {
            SetTool(EditorTool.Select);
            return;
        }

        editor.ClearSelection();
    }

    private bool TryEditSelectedLabel()
    {
        if (editor.SelectedIds.Count != 1)
        {
            return false;
        }

        RequestLabelEdit(editor.SelectedIds.First());
        return true;
    }

    private bool TrySelectTool(CanvasKey key, CanvasModifiers modifiers)
    {
        if (modifiers.HasFlag(CanvasModifiers.Alt) || !CanvasKeys.IsLetter(key) || EditorTools.FromShortcut(CanvasKeys.Letter(key)) is not { } tool)
        {
            return false;
        }

        SetTool(tool);
        return true;
    }

    /// <summary>Moves the selection live; <see cref="Tick"/> commits the burst once the keys rest for the commit delay.</summary>
    private void Nudge(CanvasKey key, bool large)
    {
        if (editor.SelectionRoots.Count == 0)
        {
            return;
        }

        var step = large ? DiagramEditor.NudgeLargeStep : DiagramEditor.NudgeStep;
        var (dx, dy) = key switch
        {
            CanvasKey.Left => (-step, 0d),
            CanvasKey.Right => (step, 0d),
            CanvasKey.Up => (0d, -step),
            _ => (0d, step),
        };
        editor.Nudge(dx, dy);
        nudgeIdleMs = 0;
        Invalidate();
    }

    private void SetSpaceHeld(bool held)
    {
        if (spaceHeld == held)
        {
            return;
        }

        spaceHeld = held;
        RefreshHover();
        Invalidate();
    }
}
