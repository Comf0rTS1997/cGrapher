using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

public sealed partial class CanvasView
{
    // The design opens the picker this far below and right of the release point.
    private const double PickerOffset = 8;

    private bool pickerOpen;
    private bool menuOpen;
    private string? pendingLabelEditId;
    private bool labelEditorFocusPending;
    private FlyoutPresenter? pickerPresenter;

    private void OnShapePickerRequested(object? sender, CanvasPickerRequestedEventArgs args)
    {
        var options = new FlyoutShowOptions
        {
            Position = new Point(args.ScreenPoint.X + PickerOffset, args.ScreenPoint.Y + PickerOffset),
            Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft,
        };

        ShapePickerFlyout.ShowAt(SurfaceHost, options);
    }

    private void OnShapePickerClosed(object? sender, EventArgs args)
    {
        ShapePickerFlyout.Hide();
    }

    private void OnShapePickerFlyoutOpening(object? sender, object args)
    {
        pickerOpen = true;
    }

    // Light dismiss cancels the pending wire; after a choice the picker is already closed and this does nothing.
    private void OnShapePickerFlyoutClosed(object? sender, object args)
    {
        pickerOpen = false;
        interaction?.CancelPicker();
        OpenDeferredLabelEdit();
    }

    // Keys are read as they tunnel down from the presenter, before a focused button can take Enter or focus on the presenter loses letters.
    private void OnShapePickerFlyoutOpened(object? sender, object args)
    {
        if (FindPresenter(ShapePicker) is not { } presenter || ReferenceEquals(presenter, pickerPresenter))
        {
            return;
        }

        if (pickerPresenter is not null)
        {
            pickerPresenter.PreviewKeyDown -= OnShapePickerKeyDown;
        }

        presenter.PreviewKeyDown += OnShapePickerKeyDown;
        pickerPresenter = presenter;
    }

    private static FlyoutPresenter? FindPresenter(DependencyObject content)
    {
        for (var current = VisualTreeHelper.GetParent(content); current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is FlyoutPresenter presenter)
            {
                return presenter;
            }
        }

        return null;
    }

    // Letters pick a shape, Enter keeps a loose end and Escape cancels; Space and arrows stay with the focused button.
    private void OnShapePickerKeyDown(object sender, KeyRoutedEventArgs args)
    {
        var key = CanvasKeys.FromVirtualKey((int)args.Key);
        if (interaction is null || key is CanvasKey.None or CanvasKey.Space or CanvasKey.Left or CanvasKey.Right or CanvasKey.Up or CanvasKey.Down)
        {
            return;
        }

        args.Handled = interaction.KeyDown(key, CurrentModifiers());
    }

    private void OnShapeChosen(DiagramNodeKind kind)
    {
        interaction?.CompletePicker(kind);
    }

    private void OnLooseEndChosen()
    {
        interaction?.CompletePickerLooseEnd();
    }

    private void OnContextMenuRequested(object? sender, CanvasContextMenuRequestedEventArgs args)
    {
        var menu = contextMenu.Build(args);
        menu.OverlayInputPassThroughElement = this;
        menu.Opening += OnContextMenuOpening;
        menu.Closed += OnContextMenuClosed;
        menu.ShowAt(SurfaceHost, new FlyoutShowOptions { Position = new Point(args.ScreenPoint.X, args.ScreenPoint.Y) });
    }

    private void OnContextMenuOpening(object? sender, object args)
    {
        menuOpen = true;
    }

    private void OnContextMenuClosed(object? sender, object args)
    {
        menuOpen = false;
        OpenDeferredLabelEdit();
    }

    // A closing flyout hands focus back to the canvas, which would blur and commit an editor opened meanwhile.
    private void OnLabelEditRequested(object? sender, CanvasLabelEditRequestedEventArgs args)
    {
        if (pickerOpen || menuOpen)
        {
            trace.Write(CanvasInputTraceText.EditorArea, $"open deferred id={args.ObjectId} reason=popup");
            pendingLabelEditId = args.ObjectId;
            return;
        }

        OpenLabelEditor(args.ObjectId);
    }

    private void OpenDeferredLabelEdit()
    {
        if (pendingLabelEditId is not { } objectId || pickerOpen || menuOpen)
        {
            return;
        }

        pendingLabelEditId = null;
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            if (interaction?.EditingObjectId == objectId)
            {
                OpenLabelEditor(objectId);
            }
        });
    }

    // XAML still handles the press or release that asked for the editor and may move focus, which would blur it, so focus waits for the pointer to come up.
    private void OpenLabelEditor(string objectId)
    {
        if (!labelEditor.Open(objectId, colors))
        {
            return;
        }

        if (gesturePointerId is not null || releasingPointer)
        {
            labelEditorFocusPending = true;
            return;
        }

        FocusLabelEditor();
    }

    // Queued behind the input system's own handling of the release that ended the press.
    private void FocusPendingLabelEditor()
    {
        if (!labelEditorFocusPending || gesturePointerId is not null)
        {
            return;
        }

        labelEditorFocusPending = false;
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, FocusLabelEditor);
    }

    // Focusing XAML activates the window, which a non-interactive window never does.
    private void FocusLabelEditor()
    {
        if (inputMode.IsInteractive)
        {
            labelEditor.Focus();
        }
    }

    // Closing the editor would otherwise leave focus on its collapsed box, where a context menu would also hand it back, so the canvas takes it.
    private void OnLabelEditCommitRequested(object? sender, EventArgs args)
    {
        if (labelEditor.IsOpen)
        {
            labelEditor.Commit();
            FocusSurface();
            return;
        }

        pendingLabelEditId = null;
        interaction?.LabelEditEnded();
    }

    private void OnLabelEditorEnded(object? sender, EventArgs args)
    {
        interaction?.LabelEditEnded();
    }
}
