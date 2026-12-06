using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using CGrapher.Core.Export;
using CGrapher.Pdf;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CGrapher.App.Export;

/// <summary>Prepares scene images for PDF: JPEGs that viewers decode pass through untouched, everything else is decoded to pixels like the canvas decodes it.</summary>
public sealed class ExportPdfImages
{
    private const int RgbaBytes = 4;
    private const int RgbBytes = 3;
    private const int AlphaIndex = 3;
    private const byte JpegStart = 0xFF;
    private const byte JpegStartOfImage = 0xD8;

    /// <summary>Prepares every image the scene draws, once per image; images that cannot be read stay missing so a placeholder stands in, as on the canvas.</summary>
    public async Task<ExportPdfImageSet> LoadAsync(ExportScene scene, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var prepared = new Dictionary<string, ExportPdfImageData?>(StringComparer.Ordinal);
        foreach (var image in scene.AllPrimitives().OfType<ExportImagePrimitive>().DistinctBy(primitive => primitive.ImageId))
        {
            cancellationToken.ThrowIfCancellationRequested();
            prepared[image.ImageId] = IsPassThroughJpeg(image) ? new ExportPdfImageData(image.Data, null) : await DecodeOrMissingAsync(image).ConfigureAwait(false);
        }

        return new ExportPdfImageSet(prepared);
    }

    // A JPEG passes through when DCTDecode can show it and its frame has the size the scene placed, so no orientation is pending.
    private static bool IsPassThroughJpeg(ExportImagePrimitive image)
    {
        var data = image.Data.Span;
        if (data.Length < 2 || data[0] != JpegStart || data[1] != JpegStartOfImage)
        {
            return false;
        }

        try
        {
            var info = PdfJpegInfo.Read(data);
            return info.Width == image.PixelWidth && info.Height == image.PixelHeight;
        }
        catch (PdfImageFormatException exception)
        {
            Trace.TraceInformation($"PDF export: image '{image.ImageId}' is decoded instead of passed through: {exception.Message}");
            return false;
        }
    }

    private static async Task<ExportPdfImageData?> DecodeOrMissingAsync(ExportImagePrimitive image)
    {
        try
        {
            return new ExportPdfImageData(ReadOnlyMemory<byte>.Empty, await DecodeAsync(image.Data).ConfigureAwait(false));
        }
        catch (Exception exception) when (exception is COMException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            // Damaged or unsupported bytes are not fatal: the export shows the canvas's missing-image placeholder instead.
            Trace.TraceWarning($"Image '{image.ImageId}' could not be decoded for the PDF: {exception}");
            return null;
        }
    }

    // Decodes like the canvas: EXIF orientation applied and colour managed to sRGB, at full resolution with straight alpha.
    private static async Task<PdfPixelImage> DecodeAsync(ReadOnlyMemory<byte> data)
    {
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(data.ToArray().AsBuffer()).AsTask().ConfigureAwait(false);
        stream.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(stream).AsTask().ConfigureAwait(false);
        var pixels = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Rgba8,
            BitmapAlphaMode.Straight,
            new BitmapTransform(),
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb).AsTask().ConfigureAwait(false);
        return Split((int)decoder.OrientedPixelWidth, (int)decoder.OrientedPixelHeight, pixels.DetachPixelData());
    }

    // PDF keeps colour and alpha apart; fully opaque images get no alpha at all.
    private static PdfPixelImage Split(int width, int height, byte[] rgba)
    {
        var count = width * height;
        var rgb = new byte[count * RgbBytes];
        var alpha = new byte[count];
        var opaque = true;
        for (var i = 0; i < count; i++)
        {
            rgba.AsSpan(i * RgbaBytes, RgbBytes).CopyTo(rgb.AsSpan(i * RgbBytes));
            alpha[i] = rgba[(i * RgbaBytes) + AlphaIndex];
            opaque &= alpha[i] == byte.MaxValue;
        }

        return opaque ? new PdfPixelImage(width, height, rgb) : new PdfPixelImage(width, height, rgb, alpha);
    }
}
