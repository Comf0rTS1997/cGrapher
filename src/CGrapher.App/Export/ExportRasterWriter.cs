using System.Numerics;
using CGrapher.App.Common;
using CGrapher.Core.Export;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.UI;

namespace CGrapher.App.Export;

/// <summary>Writes PNG, JPEG, BMP, TIFF and GIF files by drawing the scene with Win2D at the export's scale.</summary>
public sealed class ExportRasterWriter
{
    // The render target works in pixels; the transform applies the export scale and the file records the DPI.
    private const float PixelDpi = 96;
    private const string JpegQualityProperty = "ImageQuality";
    private const string TiffCompressionProperty = "TiffCompressionMethod";
    private const string TooLargeKey = "ExportTooLarge";
    private const float PercentPerUnit = 100;

    // WICTiffCompressionLZW: lossless and widely supported, unlike WIC's uncompressed default.
    private const byte TiffLzwCompression = 4;

    private readonly ExportWin2DRenderer renderer;
    private readonly AppStrings strings;

    public ExportRasterWriter(ExportWin2DRenderer renderer, AppStrings strings)
    {
        this.renderer = renderer;
        this.strings = strings;
    }

    /// <summary>Draws and encodes the scene into the stream, which must be seekable; decoding, drawing and encoding all run on a worker thread.</summary>
    public Task WriteAsync(ExportScene scene, ExportOptions options, Stream output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(output);
        var format = options.FormatInfo;
        if (!format.IsRaster)
        {
            throw new ArgumentException($"{format.DisplayName} is not a raster format.", nameof(options));
        }

        var size = ExportSizing.Raster(options.Raster, scene.Width, scene.Height);
        if (size.IsTooLarge)
        {
            throw new ExportException(strings.Format(TooLargeKey, size.PixelWidth, size.PixelHeight));
        }

        return Task.Run(() => DrawAndEncodeAsync(scene, options, size, output, cancellationToken), cancellationToken);
    }

    private static Guid EncoderId(ExportFormat format) => format switch
    {
        ExportFormat.Png => BitmapEncoder.PngEncoderId,
        ExportFormat.Jpeg => BitmapEncoder.JpegEncoderId,
        ExportFormat.Bmp => BitmapEncoder.BmpEncoderId,
        ExportFormat.Tiff => BitmapEncoder.TiffEncoderId,
        ExportFormat.Gif => BitmapEncoder.GifEncoderId,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a raster format."),
    };

    private static List<KeyValuePair<string, BitmapTypedValue>> EncodingOptions(ExportOptions options) => options.Format switch
    {
        ExportFormat.Jpeg => [new(JpegQualityProperty, new BitmapTypedValue(options.Raster.JpegQuality / PercentPerUnit, PropertyType.Single))],
        ExportFormat.Tiff => [new(TiffCompressionProperty, new BitmapTypedValue(TiffLzwCompression, PropertyType.UInt8))],
        _ => [],
    };

    // Cancellation is checked between the steps: a WIC flush that was cancelled midway could still be writing to the stream.
    private static async Task EncodeAsync(byte[] pixels, ExportRasterSize size, ExportOptions options, bool opaque, Stream output)
    {
        var stream = output.AsRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(EncoderId(options.Format), stream, EncodingOptions(options)).AsTask().ConfigureAwait(false);

        // Opaque exports drop the alpha channel, which keeps PNG, TIFF and GIF files smaller and JPEG and BMP valid.
        var alpha = opaque ? BitmapAlphaMode.Ignore : BitmapAlphaMode.Premultiplied;
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, alpha, (uint)size.PixelWidth, (uint)size.PixelHeight, size.Dpi, size.Dpi, pixels);
        await encoder.FlushAsync().AsTask().ConfigureAwait(false);
    }

    private async Task DrawAndEncodeAsync(ExportScene scene, ExportOptions options, ExportRasterSize size, Stream output, CancellationToken cancellationToken)
    {
        // A device of its own keeps a long export from competing with the canvas for the shared one.
        using var device = new CanvasDevice();
        using var bitmaps = new ExportWin2DBitmaps(device);
        await bitmaps.LoadAsync(scene, cancellationToken).ConfigureAwait(false);
        var pixels = Render(device, scene, bitmaps, size);
        cancellationToken.ThrowIfCancellationRequested();
        await EncodeAsync(pixels, size, options, scene.Background is not null, output).ConfigureAwait(false);
    }

    private byte[] Render(CanvasDevice device, ExportScene scene, ExportWin2DBitmaps bitmaps, ExportRasterSize size)
    {
        using var target = new CanvasRenderTarget(device, size.PixelWidth, size.PixelHeight, PixelDpi);
        using (var session = target.CreateDrawingSession())
        {
            // Pixels past the scene's last whole unit get the background too, so opaque files have no fringe at the edge.
            var background = scene.Background is { } color ? Color.FromArgb(color.A, color.R, color.G, color.B) : Color.FromArgb(0, 0, 0, 0);
            session.Clear(background);
            session.Transform = Matrix3x2.CreateScale((float)size.Scale);
            renderer.Draw(session, scene, bitmaps, size.Scale);
        }

        return target.GetPixelBytes();
    }
}
