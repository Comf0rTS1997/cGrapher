using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using CGrapher.App.Common;
using CGrapher.Core.Export;
using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CGrapher.App.Export;

/// <summary>Decoded scene images by id on one device; images that cannot be decoded stay missing so a placeholder stands in, as on the canvas.</summary>
public sealed class ExportWin2DBitmaps : IDisposable
{
    private readonly Dictionary<string, CanvasBitmap?> decoded = new(StringComparer.Ordinal);
    private bool loading;
    private bool disposed;

    public ExportWin2DBitmaps(CanvasDevice device)
    {
        Device = device;
    }

    /// <summary>Gets the device the bitmaps live on.</summary>
    public CanvasDevice Device { get; }

    /// <summary>Decodes every image the scene draws that is not decoded yet; loads must not overlap, and disposing during one is a caller bug.</summary>
    public async Task LoadAsync(ExportScene scene, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ObjectDisposedException.ThrowIf(disposed, this);
        if (loading)
        {
            throw new InvalidOperationException("Images are already being loaded; a second load would decode them twice.");
        }

        loading = true;
        try
        {
            await LoadMissingAsync(scene, cancellationToken);
        }
        finally
        {
            loading = false;
        }
    }

    /// <summary>Decoded bitmap, or null when the image could not be decoded; the image must have been loaded.</summary>
    public CanvasBitmap? Get(string imageId)
    {
        return decoded.TryGetValue(imageId, out var bitmap)
            ? bitmap
            : throw new InvalidOperationException($"Image '{imageId}' was drawn before it was loaded.");
    }

    public void Dispose()
    {
        disposed = true;
        foreach (var bitmap in decoded.Values)
        {
            bitmap?.Dispose();
        }

        decoded.Clear();
    }

    private async Task LoadMissingAsync(ExportScene scene, CancellationToken cancellationToken)
    {
        var images = scene.AllPrimitives().OfType<ExportImagePrimitive>().Select(primitive => primitive.Image).DistinctBy(image => image.Id);
        foreach (var image in images)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (decoded.ContainsKey(image.Id))
            {
                continue;
            }

            var bitmap = await DecodeOrMissingAsync(image).ConfigureAwait(false);
            if (disposed)
            {
                bitmap?.Dispose();
                throw new ObjectDisposedException(nameof(ExportWin2DBitmaps), "The images were freed while they were being loaded.");
            }

            decoded[image.Id] = bitmap;
        }
    }

    private async Task<CanvasBitmap?> DecodeOrMissingAsync(DiagramImage image)
    {
        try
        {
            return await DecodeAsync(image).ConfigureAwait(false);
        }
        catch (Exception exception) when (!Device.IsDeviceLost(exception.HResult))
        {
            // Damaged or unsupported bytes are not fatal: the export shows the canvas's missing-image placeholder instead.
            Trace.TraceWarning($"Image '{image.Id}' could not be decoded for export: {exception}");
            return null;
        }
    }

    // Decodes like the canvas: EXIF orientation applied, colour managed to sRGB and shrunk to what the device can hold.
    private async Task<CanvasBitmap> DecodeAsync(DiagramImage image)
    {
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(image.Data.ToArray().AsBuffer()).AsTask().ConfigureAwait(false);
        stream.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(stream).AsTask().ConfigureAwait(false);
        var (width, height) = ImageImportSizing.Shrink(decoder.PixelWidth, decoder.PixelHeight, Device.MaximumBitmapSizeInPixels);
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
            ColorManagementMode.ColorManageToSRgb).AsTask().ConfigureAwait(false);
        return CanvasBitmap.CreateFromSoftwareBitmap(Device, pixels);
    }
}
