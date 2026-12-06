namespace CGrapher.Pdf;

/// <summary>Builds image XObject streams: JPEG data passed through to DCTDecode, or pixels as Flate data with a soft mask for alpha.</summary>
internal static class PdfImageObjects
{
    private const int BitsPerComponent = 8;
    private const int RgbBytes = 3;
    private const int GrayBytes = 1;

    // Decode array undoing the inversion of Adobe CMYK JPEGs.
    private static readonly int[] invertedCmyk = [1, 0, 1, 0, 1, 0, 1, 0];

    public static PdfStream Jpeg(PdfJpegInfo info, ReadOnlySpan<byte> data, bool interpolate)
    {
        var dictionary = Header(info.Width, info.Height, info.ColorSpace, interpolate);
        if (info.IsInvertedCmyk)
        {
            var decode = new PdfArray();
            foreach (var value in invertedCmyk)
            {
                decode.AddInteger(value);
            }

            dictionary.Add(PdfNames.Decode, decode);
        }

        dictionary.AddName(PdfNames.Filter, PdfNames.DctDecode);
        return new PdfStream(dictionary, data.ToArray());
    }

    /// <summary>The colour image, pointing at the mask object when one is given.</summary>
    public static PdfStream Pixels(PdfPixelImage image, PdfReference? mask, bool interpolate)
    {
        var dictionary = Header(image.Width, image.Height, PdfNames.DeviceRgb, interpolate);
        if (mask is not null)
        {
            dictionary.Add(PdfNames.SMask, mask);
        }

        return Filtered(dictionary, image.Rgb.Span, image.Width, image.Height, RgbBytes);
    }

    /// <summary>The alpha channel as a DeviceGray soft mask.</summary>
    public static PdfStream Mask(PdfPixelImage image, bool interpolate)
    {
        var dictionary = Header(image.Width, image.Height, PdfNames.DeviceGray, interpolate);
        return Filtered(dictionary, image.Alpha.Span, image.Width, image.Height, GrayBytes);
    }

    private static PdfDictionary Header(int width, int height, string colorSpace, bool interpolate)
    {
        var dictionary = new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.XObject)
            .AddName(PdfNames.Subtype, PdfNames.Image)
            .AddInteger(PdfNames.Width, width)
            .AddInteger(PdfNames.Height, height)
            .AddName(PdfNames.ColorSpace, colorSpace)
            .AddInteger(PdfNames.BitsPerComponent, BitsPerComponent);
        if (interpolate)
        {
            dictionary.Add(PdfNames.Interpolate, new PdfBoolean(true));
        }

        return dictionary;
    }

    private static PdfStream Filtered(PdfDictionary dictionary, ReadOnlySpan<byte> samples, int width, int height, int bytesPerPixel)
    {
        var parameters = new PdfDictionary()
            .AddInteger(PdfNames.Predictor, PdfPngPredictor.OptimumPredictor)
            .AddInteger(PdfNames.Colors, bytesPerPixel)
            .AddInteger(PdfNames.BitsPerComponent, BitsPerComponent)
            .AddInteger(PdfNames.Columns, width);
        dictionary.Add(PdfNames.DecodeParms, parameters);
        return PdfStream.Compressed(dictionary, PdfPngPredictor.Filter(samples, width, height, bytesPerPixel));
    }
}
