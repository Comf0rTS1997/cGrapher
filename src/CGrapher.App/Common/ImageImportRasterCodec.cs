using CGrapher.Core.Editing;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CGrapher.App.Common;

/// <summary>Decodes raster images with the Windows imaging codecs, downscales them while decoding and re-encodes them as PNG or JPEG.</summary>
internal static class ImageImportRasterCodec
{
    public const string PngMimeType = "image/png";
    public const string JpegMimeType = "image/jpeg";

    private const string JpegQualityProperty = "ImageQuality";
    private const float JpegQuality = 0.9f;

    /// <summary>Decodes the first frame (EXIF orientation applied) straight to the editor's image size and encodes it.</summary>
    public static async Task<ImageImportData> ImportAsync(IRandomAccessStream source, string fileName)
    {
        var decoder = await BitmapDecoder.CreateAsync(source);
        var isJpeg = decoder.DecoderInformation.CodecId == BitmapDecoder.JpegDecoderId;

        // The transform scales the stored frame before EXIF orientation turns it, so the target uses the unrotated size.
        var (width, height) = ImageImportSizing.Shrink(decoder.PixelWidth, decoder.PixelHeight, DiagramEditor.ImageMaxPixels);
        var transform = new BitmapTransform
        {
            ScaledWidth = (uint)width,
            ScaledHeight = (uint)height,
            InterpolationMode = BitmapInterpolationMode.Fant,
        };

        using var bitmap = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            isJpeg ? BitmapAlphaMode.Ignore : BitmapAlphaMode.Straight,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb);
        var data = await EncodeAsync(bitmap, isJpeg);
        return new ImageImportData(data, isJpeg ? JpegMimeType : PngMimeType, bitmap.PixelWidth, bitmap.PixelHeight, fileName);
    }

    /// <summary>Copies a whole stream into a byte array.</summary>
    public static async Task<byte[]> ReadAllBytesAsync(IRandomAccessStream stream)
    {
        var size = checked((uint)stream.Size);
        using var reader = new DataReader(stream.GetInputStreamAt(0));
        await reader.LoadAsync(size);
        var bytes = new byte[size];
        reader.ReadBytes(bytes);
        return bytes;
    }

    private static async Task<byte[]> EncodeAsync(SoftwareBitmap bitmap, bool asJpeg)
    {
        using var output = new InMemoryRandomAccessStream();
        var encoder = asJpeg
            ? await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, output, JpegOptions())
            : await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
        return await ReadAllBytesAsync(output);
    }

    private static BitmapPropertySet JpegOptions()
    {
        return new BitmapPropertySet
        {
            { JpegQualityProperty, new BitmapTypedValue(JpegQuality, PropertyType.Single) },
        };
    }
}
