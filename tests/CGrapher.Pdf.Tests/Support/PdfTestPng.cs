using System.Globalization;
using CGrapher.Pdf.Tests.Parsing;

namespace CGrapher.Pdf.Tests.Support;

/// <summary>Undoes the PNG row filters of a Flate image stream with /Predictor 15, as a viewer does.</summary>
internal static class PdfTestPng
{
    public static byte[] Unfilter(PdfTestStream image, int bytesPerPixel)
    {
        var parameters = (PdfTestDictionary)image.Dictionary["DecodeParms"]!;
        Assert.Equal(15L, parameters["Predictor"]);
        Assert.Equal((long)bytesPerPixel, parameters["Colors"]);
        var width = Convert.ToInt32(image.Dictionary["Width"], CultureInfo.InvariantCulture);
        var height = Convert.ToInt32(image.Dictionary["Height"], CultureInfo.InvariantCulture);
        Assert.Equal((long)width, parameters["Columns"]);
        var stride = width * bytesPerPixel;
        Assert.Equal((stride + 1) * height, image.Decoded.Length);
        var output = new byte[stride * height];
        for (var row = 0; row < height; row++)
        {
            var type = image.Decoded[row * (stride + 1)];
            for (var i = 0; i < stride; i++)
            {
                var left = i >= bytesPerPixel ? output[(row * stride) + i - bytesPerPixel] : 0;
                var up = row > 0 ? output[((row - 1) * stride) + i] : 0;
                var upLeft = row > 0 && i >= bytesPerPixel ? output[((row - 1) * stride) + i - bytesPerPixel] : 0;
                var prediction = type switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, upLeft),
                    _ => throw new PdfTestValidationException($"Unknown PNG filter {type} in row {row}."),
                };
                output[(row * stride) + i] = (byte)(image.Decoded[(row * (stride + 1)) + 1 + i] + prediction);
            }
        }

        return output;
    }

    private static int Paeth(int a, int b, int c)
    {
        var p = a + b - c;
        var (pa, pb, pc) = (Math.Abs(p - a), Math.Abs(p - b), Math.Abs(p - c));
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
