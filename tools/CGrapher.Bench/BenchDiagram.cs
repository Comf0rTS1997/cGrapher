using System.Text;
using System.Text.Json;

namespace CGrapher.Bench;

/// <summary>A generated diagram in z-order (sections first) that writes itself as .cgraph JSON.</summary>
internal sealed record BenchDiagram(BenchDiagramSpec Spec, IReadOnlyList<BenchNode> Nodes, IReadOnlyList<BenchWire> Wires, IReadOnlyList<BenchImage> Images)
{
    private const int FileVersion = 1;
    private const string PngMimeType = "image/png";

    public int SectionCount => Nodes.Count(node => node.IsSection);

    /// <summary>Indented JSON in the editor's own file layout, so loading it costs what loading a saved file costs.</summary>
    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", FileVersion);
            WriteArray(writer, "nodes", Nodes, WriteNode);
            WriteArray(writer, "wires", Wires, WriteWire);
            WriteArray(writer, "images", Images.Where(image => Nodes.Any(node => node.ImageId == image.Id)).ToArray(), WriteImage);
            writer.WriteStartArray("customColors");
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteArray<T>(Utf8JsonWriter writer, string name, IReadOnlyList<T> items, Action<Utf8JsonWriter, T> write)
    {
        writer.WriteStartArray(name);
        foreach (var item in items)
        {
            writer.WriteStartObject();
            write(writer, item);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteNode(Utf8JsonWriter writer, BenchNode node)
    {
        writer.WriteString("id", node.Id);
        writer.WriteString("kind", node.Kind);
        writer.WriteNumber("x", node.X);
        writer.WriteNumber("y", node.Y);
        writer.WriteNumber("width", node.Width);
        writer.WriteNumber("height", node.Height);
        writer.WriteString("label", node.Label);
        writer.WriteString("color", node.Color);
        writer.WriteString("parentId", node.ParentId);
        WriteTextStyle(writer, node.Bold, node.Italic, node.Underline, node.TextColor);
        if (node.ImageId is { } imageId)
        {
            writer.WriteString("imageId", imageId);
        }

        writer.WriteString("imageMode", node.ImageMode);
    }

    private static void WriteWire(Utf8JsonWriter writer, BenchWire wire)
    {
        writer.WriteString("id", wire.Id);
        WriteEnd(writer, "from", wire.FromNodeId, wire.FromSide, wire.FromX, wire.FromY);
        WriteEnd(writer, "to", wire.ToNodeId, wire.ToSide, wire.ToX, wire.ToY);
        writer.WriteString("routing", wire.Routing);
        writer.WriteString("color", wire.Color);
        writer.WriteNumber("width", wire.Width);
        writer.WriteBoolean("dashed", wire.Dashed);
        writer.WriteBoolean("arrowStart", wire.ArrowStart);
        writer.WriteBoolean("arrowEnd", wire.ArrowEnd);
        writer.WriteString("label", wire.Label);
        WriteTextStyle(writer, wire.Bold, wire.Italic, false, null);
    }

    private static void WriteEnd(Utf8JsonWriter writer, string name, string? nodeId, string? side, double x, double y)
    {
        writer.WriteStartObject(name);
        if (nodeId is null)
        {
            writer.WriteNumber("x", x);
            writer.WriteNumber("y", y);
        }
        else
        {
            writer.WriteString("nodeId", nodeId);
            if (side is not null)
            {
                writer.WriteString("side", side);
            }
        }

        writer.WriteEndObject();
    }

    private static void WriteTextStyle(Utf8JsonWriter writer, bool bold, bool italic, bool underline, string? textColor)
    {
        writer.WriteStartObject("textStyle");
        writer.WriteBoolean("bold", bold);
        writer.WriteBoolean("italic", italic);
        writer.WriteBoolean("underline", underline);
        if (textColor is not null)
        {
            writer.WriteString("textColor", textColor);
        }

        writer.WriteEndObject();
    }

    private static void WriteImage(Utf8JsonWriter writer, BenchImage image)
    {
        writer.WriteString("id", image.Id);
        writer.WriteString("mimeType", PngMimeType);
        writer.WriteBase64String("data", image.Data);
    }
}
