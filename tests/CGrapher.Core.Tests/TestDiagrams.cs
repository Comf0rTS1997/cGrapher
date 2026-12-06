using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Serialization;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Tests;

/// <summary>Builders and assertions shared by the test classes.</summary>
internal static class TestDiagrams
{
    private const int Precision = 9;

    public static DiagramEditor NewEditor() => new(new EditorSettings(), new DiagramFileSerializer());

    public static DiagramEditor NewEditor(EditorSettings settings) => new(settings, new DiagramFileSerializer());

    public static DiagramNode Node(string id, DiagramNodeKind kind, double x, double y, double width, double height) => new()
    {
        Id = id,
        Kind = kind,
        X = x,
        Y = y,
        Width = width,
        Height = height,
    };

    public static DiagramNode Rect(string id, double x, double y, double width, double height) =>
        Node(id, DiagramNodeKind.Rectangle, x, y, width, height);

    public static DiagramNode Section(string id, double x, double y, double width, double height) =>
        Node(id, DiagramNodeKind.Section, x, y, width, height);

    public static DiagramDocument Document(IEnumerable<DiagramNode> nodes)
    {
        var document = new DiagramDocument();
        foreach (var node in nodes)
        {
            document.AddNode(node);
        }

        return document;
    }

    public static DiagramWire Wire(string id, DiagramWireEnd from, DiagramWireEnd to) => new()
    {
        Id = id,
        From = from,
        To = to,
    };

    public static DiagramWireEnd.Attached Attached(string nodeId) => new(nodeId, null);

    public static DiagramWireEnd.Attached Attached(string nodeId, DiagramPortSide side) => new(nodeId, side);

    public static DiagramWireEnd.Loose Loose(double x, double y) => new(new GeoPoint(x, y));

    /// <summary>PNG signature and IHDR chunk, enough for the header checks.</summary>
    public static byte[] PngImage(int width, int height) =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, .. "IHDR"u8, .. BigEndian32(width), .. BigEndian32(height), 8, 6, 0, 0, 0];

    /// <summary>JPEG start, a JFIF segment and a baseline frame header, enough for the header checks.</summary>
    public static byte[] JpegImage(int width, int height) =>
        [0xFF, 0xD8, 0xFF, 0xE0, 0, 16, .. "JFIF"u8, 0, 1, 1, 0, 0, 1, 0, 1, 0, 0, 0xFF, 0xC0, 0, 11, 8, .. BigEndian16(height), .. BigEndian16(width), 1, 1, 0x11, 0];

    private static byte[] BigEndian32(int value) => [(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];

    private static byte[] BigEndian16(int value) => [(byte)(value >> 8), (byte)value];

    public static void AssertPoint(GeoPoint expected, GeoPoint actual)
    {
        Assert.Equal(expected.X, actual.X, Precision);
        Assert.Equal(expected.Y, actual.Y, Precision);
    }

    public static void AssertPoint(double expectedX, double expectedY, GeoPoint actual) => AssertPoint(new GeoPoint(expectedX, expectedY), actual);

    public static void AssertRect(double x, double y, double width, double height, GeoRect actual)
    {
        Assert.Equal(x, actual.X, Precision);
        Assert.Equal(y, actual.Y, Precision);
        Assert.Equal(width, actual.Width, Precision);
        Assert.Equal(height, actual.Height, Precision);
    }

    public static void AssertPoints(IReadOnlyList<GeoPoint> expected, IReadOnlyList<GeoPoint> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            AssertPoint(expected[i], actual[i]);
        }
    }
}
