using CGrapher.Core.Model;
using CGrapher.Core.Serialization;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class ImageFormatTests
{
    private static readonly byte[] huffmanTableSegment = [0xFF, 0xC4, 0, 3, 0];
    private static readonly byte[] exifSegmentWithFill = [0xFF, 0xFF, 0xE1, 0, 4, 0, 0];
    private static readonly byte[] startOfScan = [0xFF, 0xDA, 0, 2];

    private readonly DiagramFileSerializer serializer = new();

    public static TheoryData<string, byte[], string> BadImages => new()
    {
        { "image/gif", PngImage(1, 1), "$.images[0]: 'image/gif' is not one of: image/png, image/jpeg" },
        { "image/jpeg", PngImage(1, 1), "$.images[0]: the data is not a valid image/jpeg image" },
        { "image/png", [1, 2, 3], "the data is not a valid image/png image" },
        { "image/png", PngImage(0, 10), "the data is not a valid image/png image" },
        { "image/png", PngImage(50000, 50000), "the image is 50000 x 50000 pixels, more than 2048 on a side" },
        { "image/jpeg", JpegImage(4000, 10), "the image is 4000 x 10 pixels" },
    };

    [Fact]
    public void HeadersGiveThePixelSize()
    {
        Assert.Equal((640, 480), DiagramImageFormat.ReadPixelSize(PngImage(640, 480), DiagramImageFormat.PngMimeType));
        Assert.Equal((300, 200), DiagramImageFormat.ReadPixelSize(JpegImage(300, 200), DiagramImageFormat.JpegMimeType));
        Assert.Null(DiagramImageFormat.ReadPixelSize(PngImage(640, 480).AsSpan(0, 20), DiagramImageFormat.PngMimeType));
        Assert.Null(DiagramImageFormat.ReadPixelSize(PngImage(640, 480), "image/gif"));
    }

    [Fact]
    public void JpegWalkSkipsTablesAndFillBytesAndStopsAtTheScan()
    {
        var frame = JpegImage(120, 90)[20..];
        byte[] withTables = [0xFF, 0xD8, .. huffmanTableSegment, .. exifSegmentWithFill, .. frame];
        byte[] progressive = [.. withTables];
        progressive[withTables.Length - frame.Length + 1] = 0xC2;
        byte[] scanFirst = [0xFF, 0xD8, .. startOfScan, .. frame];

        Assert.Equal((120, 90), DiagramImageFormat.ReadPixelSize(withTables, DiagramImageFormat.JpegMimeType));
        Assert.Equal((120, 90), DiagramImageFormat.ReadPixelSize(progressive, DiagramImageFormat.JpegMimeType));
        Assert.Null(DiagramImageFormat.ReadPixelSize(scanFirst, DiagramImageFormat.JpegMimeType));
        Assert.Null(DiagramImageFormat.ReadPixelSize(withTables[..^4], DiagramImageFormat.JpegMimeType));
    }

    [Theory]
    [MemberData(nameof(BadImages))]
    public void BadImagesFailTheLoadWithADescriptiveError(string mimeType, byte[] data, string expectedFragment)
    {
        var exception = Assert.Throws<DiagramFileException>(() => serializer.Deserialize(FileWithImage(mimeType, data)));

        Assert.Contains(expectedFragment, exception.Message);
    }

    [Fact]
    public void OversizedEncodedImagesFailTheLoad()
    {
        byte[] data = [.. PngImage(10, 10), .. new byte[DiagramImageFormat.MaxEncodedBytes]];

        var exception = Assert.Throws<DiagramFileException>(() => serializer.Deserialize(FileWithImage(DiagramImageFormat.PngMimeType, data)));

        Assert.Contains("bytes, more than the", exception.Message);
    }

    [Fact]
    public void ImagesNoNodeShowsAreNotKept()
    {
        var used = Convert.ToBase64String(JpegImage(40, 30));
        var unused = Convert.ToBase64String(PngImage(40, 30));
        var json = $$"""
            {
              "version": 1,
              "nodes": [ { "id": "n1", "kind": "rectangle", "x": 0, "y": 0, "width": 100, "height": 50, "color": "blue", "parentId": null, "imageId": "i2" } ],
              "wires": [],
              "images": [ { "id": "i1", "mimeType": "image/png", "data": "{{unused}}" }, { "id": "i2", "mimeType": "image/jpeg", "data": "{{used}}" } ]
            }
            """;

        var loaded = serializer.Deserialize(json);

        Assert.Equal(["i2"], loaded.Images.Keys);
    }

    [Fact]
    public void TheEditorStoresOnlyImagesTheReaderAccepts()
    {
        var editor = NewEditor();

        Assert.Throws<ArgumentException>(() => editor.AddImage(PngImage(4096, 10), DiagramImageFormat.PngMimeType));
        Assert.Throws<ArgumentException>(() => editor.AddImage(JpegImage(10, 10), DiagramImageFormat.PngMimeType));
        Assert.Throws<ArgumentException>(() => editor.AddImage(PngImage(10, 10), "image/webp"));
        Assert.Empty(editor.Document.Images);
        Assert.NotNull(editor.AddImage(PngImage(DiagramImageFormat.MaxPixelSide, 1), DiagramImageFormat.PngMimeType));
    }

    private static string FileWithImage(string mimeType, byte[] data) =>
        $$"""{ "version": 1, "nodes": [], "wires": [], "images": [ { "id": "i1", "mimeType": "{{mimeType}}", "data": "{{Convert.ToBase64String(data)}}" } ] }""";
}
