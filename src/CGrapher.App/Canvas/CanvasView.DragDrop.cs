using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace CGrapher.App.Canvas;

public sealed partial class CanvasView
{
    private const string DropCaptionKey = "CanvasDropCaption";
    private const string UnreadableDropKey = "CanvasDropUnreadable";
    private const string DropFailedKey = "CanvasDropFailed";

    private bool dragHasImage;

    /// <summary>Raised with a message for the user when a dropped file could not be read or added; the shell shows it in the notification bar.</summary>
    public event EventHandler<string>? DropFailed;

    // The file list is only readable asynchronously, so it is checked once when the drag enters; a read-only canvas accepts no drop.
    private async void OnSurfaceDragEnter(object sender, DragEventArgs args)
    {
        dragHasImage = false;
        if (viewState.IsReadOnly || !args.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }

        var deferral = args.GetDeferral();
        try
        {
            dragHasImage = CanvasImageDrop.FirstImageFile(await args.DataView.GetStorageItemsAsync()) is not null;
            AcceptDrop(args);
        }
        catch (Exception exception) when (exception is COMException or UnauthorizedAccessException or IOException)
        {
            // Some sources offer files they cannot hand over; such a drag is simply not accepted.
            Trace.TraceWarning($"A dragged file list could not be read: {exception.Message}");
            dragHasImage = false;
        }
        catch (Exception exception)
        {
            ShowDropFailure(exception);
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void OnSurfaceDragOver(object sender, DragEventArgs args)
    {
        AcceptDrop(args);
    }

    private void OnSurfaceDragLeave(object sender, DragEventArgs args)
    {
        dragHasImage = false;
    }

    // The view only reads the dropped file; CanvasImageDrop decides whether it replaces a shape's image or adds a node.
    private async void OnSurfaceDrop(object sender, DragEventArgs args)
    {
        if (!dragHasImage || viewState.IsReadOnly || !args.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }

        dragHasImage = false;
        var world = camera.ScreenToWorld(ToGeoPoint(args.GetPosition(SurfaceHost)));
        try
        {
            if (await ReadDroppedFileAsync(args) is { } file && await imageDrop.DropAsync(file, world) is { } error)
            {
                DropFailed?.Invoke(this, error);
            }
        }
        catch (Exception exception)
        {
            ShowDropFailure(exception);
        }
    }

    // An exception leaving an async drag handler would end the app, so whatever went wrong is reported instead.
    private void ShowDropFailure(Exception exception)
    {
        Trace.TraceError($"Dragging or dropping an image failed: {exception}");
        DropFailed?.Invoke(this, strings.Format(DropFailedKey, exception.Message));
    }

    private async Task<IStorageFile?> ReadDroppedFileAsync(DragEventArgs args)
    {
        var deferral = args.GetDeferral();
        try
        {
            return CanvasImageDrop.FirstImageFile(await args.DataView.GetStorageItemsAsync());
        }
        catch (Exception exception) when (exception is COMException or UnauthorizedAccessException or IOException)
        {
            DropFailed?.Invoke(this, strings.Get(UnreadableDropKey));
            return null;
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void AcceptDrop(DragEventArgs args)
    {
        if (!dragHasImage)
        {
            return;
        }

        args.AcceptedOperation = DataPackageOperation.Copy;
        args.DragUIOverride.Caption = strings.Get(DropCaptionKey);
    }
}
