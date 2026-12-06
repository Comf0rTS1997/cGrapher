using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices.WindowsRuntime;
using CGrapher.App.Common;
using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CGrapher.App.Canvas;

/// <summary>Decoded document images by id, loaded asynchronously on first use; images that cannot be decoded are remembered as missing.</summary>
internal sealed class CanvasImageCache
{
    // Imported images are at most ImageMaxPixels wide, so more pixels than that at full zoom only cost memory.
    private const int MaxDecodedPixels = DiagramEditor.ImageMaxPixels * (int)CameraMath.MaxZoom;

    private readonly Dictionary<string, CanvasBitmap?> decoded = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Task> loading = new(StringComparer.Ordinal);
    private CanvasDevice device;
    private int generation;

    public CanvasImageCache(CanvasDevice device)
    {
        this.device = device;
    }

    /// <summary>A requested image finished decoding or failed; redraw to show it or its placeholder.</summary>
    public event EventHandler? ImageLoaded;

    /// <summary>True while a requested image is still decoding.</summary>
    public bool IsLoading => loading.Count > 0;

    /// <summary>Decoded bitmap, or null while it is still loading or when it is missing.</summary>
    public CanvasBitmap? Get(DiagramDocument document, string imageId)
    {
        if (decoded.TryGetValue(imageId, out var bitmap))
        {
            return bitmap;
        }

        if (loading.TryGetValue(imageId, out var task))
        {
            // Only a lost device faults the load; rethrowing lets the canvas control recreate it.
            if (task.Exception is { } failure)
            {
                ExceptionDispatchInfo.Throw(failure.InnerException ?? failure);
            }

            return null;
        }

        if (document.Images.TryGetValue(imageId, out var image))
        {
            loading[imageId] = LoadAsync(image, device, generation);
        }

        return null;
    }

    /// <summary>True when the image is not in the document or its bytes could not be decoded, so a placeholder stands in.</summary>
    public bool IsMissing(DiagramDocument document, string imageId) =>
        !document.Images.ContainsKey(imageId) || (decoded.TryGetValue(imageId, out var bitmap) && bitmap is null);

    public void Reset(CanvasDevice newDevice)
    {
        Clear();
        device = newDevice;
    }

    /// <summary>Forgets every image, for example when another document replaces the current one.</summary>
    public void Clear()
    {
        generation++;
        foreach (var bitmap in decoded.Values)
        {
            bitmap?.Dispose();
        }

        decoded.Clear();
        loading.Clear();
    }

    // Decodes straight to a size the device can hold, so an oversized image never reaches Direct2D at full resolution.
    private static async Task<CanvasBitmap> DecodeAsync(DiagramImage image, CanvasDevice device)
    {
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(image.Data.ToArray().AsBuffer());
        stream.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        var maxPixels = Math.Min(device.MaximumBitmapSizeInPixels, MaxDecodedPixels);

        // The transform scales the stored frame before EXIF orientation turns it, so the target uses the unrotated size.
        var (width, height) = ImageImportSizing.Shrink(decoder.PixelWidth, decoder.PixelHeight, maxPixels);
        var transform = new BitmapTransform
        {
            ScaledWidth = (uint)width,
            ScaledHeight = (uint)height,
            InterpolationMode = BitmapInterpolationMode.Fant,
        };

        using var pixels = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb);
        return CanvasBitmap.CreateFromSoftwareBitmap(device, pixels);
    }

    private async Task LoadAsync(DiagramImage image, CanvasDevice owner, int requestGeneration)
    {
        CanvasBitmap? bitmap;
        try
        {
            bitmap = await DecodeAsync(image, owner);
        }
        catch (Exception exception) when (!owner.IsDeviceLost(exception.HResult))
        {
            // Damaged, unsupported or oversized bytes are not fatal: the image is drawn as a placeholder instead.
            Trace.TraceWarning($"Image '{image.Id}' could not be decoded: {exception}");
            bitmap = null;
        }

        if (requestGeneration != generation)
        {
            bitmap?.Dispose();
            return;
        }

        loading.Remove(image.Id);
        decoded[image.Id] = bitmap;
        ImageLoaded?.Invoke(this, EventArgs.Empty);
    }
}
