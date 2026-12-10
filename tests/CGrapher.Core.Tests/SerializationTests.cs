using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Serialization;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class SerializationTests
{
    private const string Node = """{ "id": "n1", "kind": "rectangle", "x": 0, "y": 0, "width": 100, "height": 50, "color": "blue", "parentId": null }""";
    private const string SecondNode = """{ "id": "n2", "kind": "ellipse", "x": 200, "y": 0, "width": 100, "height": 50, "color": "gray", "parentId": null }""";

    /// <summary>Base64 of a 1 x 1 PNG header.</summary>
    private const string TinyPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAA=";

    private readonly DiagramFileSerializer serializer = new();

    [Fact]
    public void RoundTripPreservesNodesWiresImagesAndCustomColours()
    {
        var editor = BuildRichDiagram(out var usedImageId);

        var loaded = serializer.Deserialize(editor.Serialize());

        Assert.Equal(editor.Document.Nodes, loaded.Nodes);
        Assert.Equal(editor.Document.Wires, loaded.Wires);
        Assert.Equal(editor.Document.CustomColors, loaded.CustomColors);
        var image = Assert.Single(loaded.Images.Values);
        Assert.Equal(usedImageId, image.Id);
        Assert.Equal("image/png", image.MimeType);
        Assert.Equal(PngImage(64, 32), image.Data.ToArray());
    }

    [Fact]
    public void AFreeWireRoundTripsWithBothLooseEnds()
    {
        var editor = NewEditor();
        var wire = editor.AddWire(Loose(10.5, 20), Loose(300, -40));
        editor.SetLabel(wire.Id, "free");
        editor.SetWireRouting(DiagramRouting.Straight);

        var loaded = serializer.Deserialize(editor.Serialize());

        var roundTripped = Assert.Single(loaded.Wires);
        Assert.Equal(editor.Document.GetWire(wire.Id), roundTripped);
        Assert.True(roundTripped.IsFree);
    }

    [Fact]
    public void FileIsVersionedCamelCaseJsonWithExplicitParents()
    {
        var editor = BuildRichDiagram(out _);

        var json = editor.Serialize();

        Assert.Contains("\"version\": 1", json);
        Assert.Contains("\"kind\": \"roundedRectangle\"", json);
        Assert.Contains("\"parentId\": null", json);
        Assert.Contains("\"routing\": \"curved\"", json);
        Assert.Contains("\"side\": \"east\"", json);
        Assert.Contains("\"customColors\": [", json);
        Assert.DoesNotContain("\"ParentId\"", json);
    }

    [Fact]
    public async Task StreamRoundTripMarksTheEditorSaved()
    {
        var editor = BuildRichDiagram(out _);
        using var stream = new MemoryStream();

        await editor.SaveAsync(stream, CancellationToken.None);
        Assert.False(editor.IsDirty);
        stream.Position = 0;
        var other = NewEditor();
        await other.LoadAsync(stream, CancellationToken.None);

        Assert.Equal(editor.Document.Nodes, other.Document.Nodes);
        Assert.False(other.IsDirty);
        Assert.False(other.CanUndo);
    }

    [Fact]
    public void FilesWithoutParentIdsAreReparentedGeometrically()
    {
        const string json = """
            {
              "version": 1,
              "nodes": [
                { "id": "s1", "kind": "section", "x": 0, "y": 0, "width": 400, "height": 300, "color": "gray" },
                { "id": "n2", "kind": "rectangle", "x": 50, "y": 50, "width": 100, "height": 50, "color": "blue" }
              ],
              "wires": []
            }
            """;

        var loaded = serializer.Deserialize(json);

        Assert.Equal("s1", loaded.GetNode("n2").ParentId);
    }

    [Fact]
    public void ExplicitNullParentsAreKeptAndOmittedSidesStayAutomatic()
    {
        const string json = """
            {
              "version": 1,
              "nodes": [
                { "id": "s1", "kind": "section", "x": 0, "y": 0, "width": 400, "height": 300, "color": "gray", "parentId": null },
                { "id": "n2", "kind": "rectangle", "x": 50, "y": 50, "width": 100, "height": 50, "color": "blue", "parentId": null }
              ],
              "wires": [ { "id": "w3", "from": { "nodeId": "n2" }, "to": { "x": 900, "y": 0 }, "routing": "straight", "color": "gray", "width": 1.5, "arrowEnd": true } ]
            }
            """;

        var loaded = serializer.Deserialize(json);

        Assert.Null(loaded.GetNode("n2").ParentId);
        Assert.Equal(Attached("n2"), loaded.GetWire("w3").From);
        Assert.Equal(DiagramTextStyle.Plain, loaded.GetWire("w3").TextStyle);
        Assert.Equal(DiagramImageMode.Icon, loaded.GetNode("n2").ImageMode);
    }

    [Fact]
    public void FontsRoundTripAndAreWrittenOnlyWhenSet()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var plain = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(600, 0));
        var wire = editor.AddWire(Attached(shape.Id), Attached(plain.Id));
        editor.Select([shape.Id, wire.Id]);
        editor.SetFontFamily("Georgia");
        editor.SetFontSize(10.5);

        var json = editor.Serialize();
        var loaded = serializer.Deserialize(json);

        Assert.Equal(editor.Document.Nodes, loaded.Nodes);
        Assert.Equal(editor.Document.Wires, loaded.Wires);
        Assert.Equal(("Georgia", 10.5), (loaded.GetWire(wire.Id).TextStyle.FontFamily, loaded.GetWire(wire.Id).TextStyle.FontSize));
        Assert.Equal(2, CountOf(json, "\"fontFamily\": \"Georgia\""));
        Assert.Equal(2, CountOf(json, "\"fontSize\": 10.5"));
        Assert.Contains("\"version\": 1", json);
    }

    [Fact]
    public void TextStylesWithoutFontsFollowTheDefault()
    {
        const string json = """
            {
              "version": 1,
              "nodes": [ { "id": "n1", "kind": "rectangle", "x": 0, "y": 0, "width": 100, "height": 50, "color": "blue", "parentId": null, "textStyle": { "bold": true, "textColor": "red" } } ],
              "wires": []
            }
            """;

        var style = serializer.Deserialize(json).GetNode("n1").TextStyle;

        Assert.Equal(new DiagramTextStyle(true, false, false, DiagramColor.FromKey(PaletteKey.Red)), style);
        Assert.Null(style.FontFamily);
        Assert.Null(style.FontSize);
    }

    [Theory]
    [InlineData("""{ "fontFamily": "" }""", "$.nodes[0].textStyle.fontFamily: the value is missing or empty")]
    [InlineData("""{ "fontFamily": "  " }""", "$.nodes[0].textStyle.fontFamily: the value is missing or empty")]
    [InlineData("""{ "fontSize": 7.5 }""", "$.nodes[0].textStyle.fontSize: font size 7.5 is outside 8 to 72")]
    [InlineData("""{ "fontSize": 73 }""", "$.nodes[0].textStyle.fontSize: font size 73 is outside 8 to 72")]
    public void BadFontsFailWithADescriptiveError(string textStyle, string expectedFragment)
    {
        var json = $$"""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue", "textStyle": {{textStyle}} } ], "wires": [] }""";

        var exception = Assert.Throws<DiagramFileException>(() => serializer.Deserialize(json));

        Assert.Contains(expectedFragment, exception.Message);
    }

    [Fact]
    public void BadWireFontsNameTheWirePath()
    {
        var json = $$"""{ "version": 1, "nodes": [ {{Node}}, {{SecondNode}} ], "wires": [ { "id": "w1", "from": { "nodeId": "n1" }, "to": { "nodeId": "n2" }, "routing": "elbow", "color": "gray", "width": 2, "textStyle": { "fontSize": 100 } } ] }""";

        var exception = Assert.Throws<DiagramFileException>(() => serializer.Deserialize(json));

        Assert.Contains("$.wires[0].textStyle.fontSize: font size 100 is outside", exception.Message);
    }

    [Fact]
    public void NewIdsContinueAfterTheHighestLoadedId()
    {
        const string json = $$"""
            {
              "version": 1,
              "nodes": [ { "id": "n7", "kind": "rectangle", "x": 0, "y": 0, "width": 100, "height": 50, "color": "blue", "parentId": null, "imageId": "i3" } ],
              "wires": [ { "id": "w12", "from": { "nodeId": "n7" }, "to": { "x": 300, "y": 0 }, "routing": "elbow", "color": "gray", "width": 2 } ],
              "images": [ { "id": "i3", "mimeType": "image/png", "data": "{{TinyPng}}" } ]
            }
            """;
        var editor = NewEditor();

        editor.Load(json);
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));

        Assert.Equal("n13", node.Id);
        Assert.Equal(new GeoPoint(300, 0), Assert.IsType<DiagramWireEnd.Loose>(editor.Document.GetWire("w12").To).Point);
    }

    [Fact]
    public void FailedLoadLeavesTheCurrentDocumentUntouched()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));

        Assert.Throws<DiagramFileException>(() => editor.Load("{ broken"));

        Assert.Equal(node, Assert.Single(editor.Document.Nodes));
        Assert.True(editor.CanUndo);
    }

    [Theory]
    [InlineData("not json", "not a valid cGrapher diagram")]
    [InlineData("null", "contains no diagram")]
    [InlineData("""{ "nodes": [], "wires": [] }""", "$.version")]
    [InlineData("""{ "version": 2, "nodes": [], "wires": [] }""", "version 2 is not supported")]
    [InlineData("""{ "version": 1, "wires": [] }""", "$.nodes")]
    [InlineData("""{ "version": 1, "nodes": [] }""", "$.wires")]
    [InlineData("""{ "version": 1, "nodes": [ null ], "wires": [] }""", "$.nodes[0]: the entry is null")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "blob", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue" } ], "wires": [] }""", "$.nodes[0].kind: 'blob' is not one of")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 0, "height": 1, "color": "blue" } ], "wires": [] }""", "$.nodes[0].width")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "y": 0, "width": 1, "height": 1, "color": "blue" } ], "wires": [] }""", "$.nodes[0].x: the number is missing")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 1, "height": 1, "color": "pink" } ], "wires": [] }""", "$.nodes[0].color")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue", "imageId": "i9" } ], "wires": [] }""", "$.nodes[0].imageId")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue", "parentId": "n9" } ], "wires": [] }""", "parent 'n9' does not exist")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue", "parentId": "n1" } ], "wires": [] }""", "is not a section")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "a", "kind": "section", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue", "parentId": "b" }, { "id": "b", "kind": "section", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue", "parentId": "a" } ], "wires": [] }""", "forms a cycle")]
    [InlineData("""{ "version": 1, "nodes": [ { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue" }, { "id": "n1", "kind": "text", "x": 0, "y": 0, "width": 1, "height": 1, "color": "blue" } ], "wires": [] }""", "id 'n1' is used twice")]
    [InlineData("""{ "version": 1, "nodes": [], "wires": [], "customColors": [ "red" ] }""", "$.customColors[0]")]
    [InlineData("""{ "version": 1, "nodes": [], "wires": [], "images": [ { "id": "i1", "mimeType": "image/png", "data": "***" } ] }""", "not a valid cGrapher diagram")]
    [InlineData("""{ "version": 1, "nodes": [], "wires": [], "images": [ { "id": "i1", "data": "AQID" } ] }""", "$.images[0].mimeType")]
    public void BadFilesFailWithADescriptiveError(string json, string expectedFragment)
    {
        var exception = Assert.Throws<DiagramFileException>(() => serializer.Deserialize(json));

        Assert.Contains(expectedFragment, exception.Message);
    }

    [Theory]
    [InlineData("""{ "id": "w1", "from": { "nodeId": "n9" }, "to": { "nodeId": "n2" }, "routing": "elbow", "color": "gray", "width": 2 }""", "$.wires[0].from.nodeId: node 'n9' does not exist")]
    [InlineData("""{ "id": "w1", "from": { "nodeId": "n1" }, "to": { "x": 5 }, "routing": "elbow", "color": "gray", "width": 2 }""", "$.wires[0].to.y")]
    [InlineData("""{ "id": "w1", "from": { "nodeId": "n1", "side": "up" }, "to": { "nodeId": "n2" }, "routing": "elbow", "color": "gray", "width": 2 }""", "$.wires[0].from.side")]
    [InlineData("""{ "id": "w1", "from": { "nodeId": "n1" }, "to": { "nodeId": "n2" }, "routing": "zigzag", "color": "gray", "width": 2 }""", "$.wires[0].routing")]
    [InlineData("""{ "id": "w1", "from": { "nodeId": "n1" }, "to": { "nodeId": "n2" }, "routing": "elbow", "color": "gray", "width": 9 }""", "$.wires[0].width: width 9 is outside")]
    [InlineData("""{ "id": "w1", "to": { "nodeId": "n2" }, "routing": "elbow", "color": "gray", "width": 2 }""", "$.wires[0].from: the wire end is missing")]
    [InlineData("""{ "id": "n1", "from": { "nodeId": "n1" }, "to": { "nodeId": "n2" }, "routing": "elbow", "color": "gray", "width": 2 }""", "$.wires[0].id: id 'n1' is used twice")]
    public void BadWiresFailWithADescriptiveError(string wire, string expectedFragment)
    {
        var json = $$"""{ "version": 1, "nodes": [ {{Node}}, {{SecondNode}} ], "wires": [ {{wire}} ] }""";

        var exception = Assert.Throws<DiagramFileException>(() => serializer.Deserialize(json));

        Assert.Contains(expectedFragment, exception.Message);
    }

    [Fact]
    public void WiresCannotAttachToSections()
    {
        const string json = """
            {
              "version": 1,
              "nodes": [ { "id": "s1", "kind": "section", "x": 0, "y": 0, "width": 400, "height": 300, "color": "gray", "parentId": null } ],
              "wires": [ { "id": "w1", "from": { "nodeId": "s1" }, "to": { "x": 0, "y": 0 }, "routing": "elbow", "color": "gray", "width": 2 } ]
            }
            """;

        var exception = Assert.Throws<DiagramFileException>(() => serializer.Deserialize(json));

        Assert.Contains("cannot attach to section 's1'", exception.Message);
    }

    private static int CountOf(string text, string fragment) => (text.Length - text.Replace(fragment, string.Empty, StringComparison.Ordinal).Length) / fragment.Length;

    private static DiagramEditor BuildRichDiagram(out string usedImageId)
    {
        var editor = NewEditor();
        editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var a = editor.AddNode(DiagramNodeKind.RoundedRectangle, new GeoPoint(100, 100));
        var b = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(800, 100));
        editor.AddNode(DiagramNodeKind.Text, new GeoPoint(800, 400));
        editor.Select(b.Id);
        editor.SetColor(editor.AddCustomColor(PaletteRgb.Parse("#123456"), PaletteTheme.Light));
        usedImageId = editor.AddImage(PngImage(64, 32), "image/png");
        editor.AddImage(JpegImage(9, 9), "image/jpeg");
        editor.SetImage(usedImageId);
        editor.SetImageMode(DiagramImageMode.Fill);
        var wire = editor.AddWire(Attached(a.Id, DiagramPortSide.East), Attached(b.Id));
        editor.SetLabel(wire.Id, "flows");
        editor.ToggleTextFormat(DiagramEditorTextFormat.Italic);
        editor.SetTextColor(DiagramColor.FromKey(PaletteKey.Red));
        editor.AddWireWithLooseEnd(Attached(b.Id), new GeoPoint(1200, 300));
        editor.SetWireRouting(DiagramRouting.Curved);
        editor.SetWireDashed(true);
        editor.SetArrowStart(true);
        return editor;
    }
}
