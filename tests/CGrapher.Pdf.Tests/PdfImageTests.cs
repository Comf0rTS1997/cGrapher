using CGrapher.Pdf.Tests.Parsing;
using CGrapher.Pdf.Tests.Support;

namespace CGrapher.Pdf.Tests;

public sealed class PdfImageTests
{
    [Fact]
    public void JpegPassesThroughUnchanged()
    {
        var jpeg = PdfTestJpegs.Rgb(640, 480);
        var (document, canvas) = PdfTestDocuments.WithPage();
        var image = document.AddJpeg(jpeg, true);
        canvas.DrawImage(image, 10, 20, 64, 48);

        var file = PdfTestDocuments.SaveAndParse(document);
        var stream = file.Stream(file.PageResources(0, "XObject")["Im1"]);

        Assert.Equal(jpeg, stream.Raw);
        Assert.Equal("DCTDecode", stream.Dictionary.NameOf("Filter"));
        Assert.Equal("DeviceRGB", stream.Dictionary.NameOf("ColorSpace"));
        Assert.Equal(640L, stream.Dictionary["Width"]);
        Assert.Equal(480L, stream.Dictionary["Height"]);
        Assert.Equal(8L, stream.Dictionary["BitsPerComponent"]);
        Assert.Equal(true, stream.Dictionary["Interpolate"]);
        Assert.Equal((640, 480), (image.PixelWidth, image.PixelHeight));
    }

    [Fact]
    public void ImageIsDrawnUprightInItsRectangle()
    {
        var (document, canvas) = PdfTestDocuments.WithPage();
        canvas.DrawImage(document.AddJpeg(PdfTestJpegs.Rgb(2, 2), false), 10, 20, 64, 48);

        var operations = PdfTestDocuments.SaveAndParse(document).PageOperations(0).Skip(1).ToList();

        Assert.Equal(["q", "cm", "Do", "Q"], operations.Operators());
        Assert.Equal("64 0 0 -48 10 68 cm", operations[1].ToString());
    }

    [Fact]
    public void GrayAndProgressiveJpegsPassThrough()
    {
        var info = PdfJpegInfo.Read(PdfTestJpegs.Create(PdfTestJpegs.Progressive, 30, 20, 1, 8, false));

        Assert.Equal(new PdfJpegInfo(30, 20, 1, false), info);
        Assert.Equal("DeviceGray", info.ColorSpace);
    }

    [Fact]
    public void AdobeCmykJpegGetsAnInvertingDecodeArray()
    {
        var document = PdfTestDocuments.Create();
        var page = document.AddPage(100, 100);
        page.Canvas.DrawImage(document.AddJpeg(PdfTestJpegs.Create(PdfTestJpegs.Baseline, 8, 8, 4, 8, true), false), 0, 0, 10, 10);

        var file = PdfTestDocuments.SaveAndParse(document);
        var stream = file.Stream(file.PageResources(0, "XObject")["Im1"]);

        Assert.Equal("DeviceCMYK", stream.Dictionary.NameOf("ColorSpace"));
        Assert.Equal([1L, 0L, 1L, 0L, 1L, 0L, 1L, 0L], (List<object?>)stream.Dictionary["Decode"]!);
    }

    [Theory]
    [InlineData(PdfTestJpegs.Lossless, 8, 3, "coding process")]
    [InlineData(PdfTestJpegs.Baseline, 12, 3, "12-bit")]
    [InlineData(PdfTestJpegs.Baseline, 8, 2, "2 colour components")]
    public void JpegsViewersCannotDecodeAreRejected(byte frame, int precision, int components, string reason)
    {
        var jpeg = PdfTestJpegs.Create(frame, 10, 10, components, precision, false);

        var exception = Assert.Throws<PdfImageFormatException>(() => PdfTestDocuments.Create().AddJpeg(jpeg, false));
        Assert.Contains(reason, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MalformedJpegsAreRejected()
    {
        var jpeg = PdfTestJpegs.Rgb(10, 10);

        Assert.Throws<PdfImageFormatException>(() => PdfJpegInfo.Read([0x89, 0x50, 0x4E, 0x47]));
        Assert.Throws<PdfImageFormatException>(() => PdfJpegInfo.Read(jpeg.AsSpan(0, 8)));
        Assert.Throws<PdfImageFormatException>(() => PdfJpegInfo.Read([0xFF, 0xD8, 0xFF, 0xDA, 0, 2]));
    }

    [Fact]
    public void PixelsWithAlphaGetASoftMask()
    {
        var rgb = new byte[] { 255, 0, 0, 0, 255, 0, 0, 0, 255, 10, 20, 30, 40, 50, 60, 70, 80, 90 };
        var alpha = new byte[] { 255, 128, 0, 1, 2, 3 };
        var (document, canvas) = PdfTestDocuments.WithPage();
        canvas.DrawImage(document.AddImage(new PdfPixelImage(3, 2, rgb, alpha), true), 0, 0, 30, 20);

        var file = PdfTestDocuments.SaveAndParse(document);
        var image = file.Stream(file.PageResources(0, "XObject")["Im1"]);
        var mask = file.Stream(image.Dictionary["SMask"]);

        Assert.Equal("DeviceRGB", image.Dictionary.NameOf("ColorSpace"));
        Assert.Equal(rgb, PdfTestPng.Unfilter(image, 3));
        Assert.Equal("DeviceGray", mask.Dictionary.NameOf("ColorSpace"));
        Assert.Equal(alpha, PdfTestPng.Unfilter(mask, 1));
        Assert.Equal(true, mask.Dictionary["Interpolate"]);
    }

    [Fact]
    public void OpaquePixelsHaveNoSoftMask()
    {
        var rgb = Enumerable.Range(0, 4 * 3 * 3).Select(value => (byte)(value * 7)).ToArray();
        var (document, canvas) = PdfTestDocuments.WithPage();
        canvas.DrawImage(document.AddImage(new PdfPixelImage(4, 3, rgb), false), 0, 0, 4, 3);

        var file = PdfTestDocuments.SaveAndParse(document);
        var image = file.Stream(file.PageResources(0, "XObject")["Im1"]);

        Assert.False(image.Dictionary.ContainsKey("SMask"));
        Assert.False(image.Dictionary.ContainsKey("Interpolate"));
        Assert.Equal(rgb, PdfTestPng.Unfilter(image, 3));
    }

    [Fact]
    public void LargerPixelImagesSurviveEveryRowFilter()
    {
        var random = new Random(7);
        var rgb = new byte[37 * 23 * 3];
        for (var i = 0; i < rgb.Length; i++)
        {
            rgb[i] = (byte)((i % 3 == 0 ? i / 9 : random.Next(256)) & 0xFF);
        }

        var (document, canvas) = PdfTestDocuments.WithPage();
        canvas.DrawImage(document.AddImage(new PdfPixelImage(37, 23, rgb), false), 0, 0, 37, 23);

        var file = PdfTestDocuments.SaveAndParse(document);

        Assert.Equal(rgb, PdfTestPng.Unfilter(file.Stream(file.PageResources(0, "XObject")["Im1"]), 3));
    }

    [Fact]
    public void PixelBuffersOfTheWrongSizeThrow()
    {
        Assert.Throws<ArgumentException>(() => new PdfPixelImage(2, 2, new byte[11]));
        Assert.Throws<ArgumentException>(() => new PdfPixelImage(2, 2, new byte[12], new byte[3]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PdfPixelImage(0, 2, Array.Empty<byte>()));
    }
}
