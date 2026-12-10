using System.Text.Json.Serialization;

namespace CGrapher.Core.Serialization;

/// <summary>Root of a .cgraph file; every member is nullable so the reader can report what is missing.</summary>
internal sealed class DiagramFileDocumentDto
{
    public int? Version { get; set; }

    public List<DiagramFileNodeDto?>? Nodes { get; set; }

    public List<DiagramFileWireDto?>? Wires { get; set; }

    public List<DiagramFileImageDto?>? Images { get; set; }

    public List<string?>? CustomColors { get; set; }
}

internal sealed class DiagramFileNodeDto
{
    public string? Id { get; set; }

    public string? Kind { get; set; }

    public double? X { get; set; }

    public double? Y { get; set; }

    public double? Width { get; set; }

    public double? Height { get; set; }

    public string? Label { get; set; }

    public string? Color { get; set; }

    /// <summary>Always written, even when null, so the reader can tell new files from older ones without parents.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? ParentId
    {
        get;
        set
        {
            field = value;
            HasParentId = true;
        }
    }

    [JsonIgnore]
    public bool HasParentId { get; private set; }

    public DiagramFileTextStyleDto? TextStyle { get; set; }

    public string? ImageId { get; set; }

    public string? ImageMode { get; set; }
}

internal sealed class DiagramFileWireDto
{
    public string? Id { get; set; }

    public DiagramFileWireEndDto? From { get; set; }

    public DiagramFileWireEndDto? To { get; set; }

    public string? Routing { get; set; }

    public string? Color { get; set; }

    public double? Width { get; set; }

    public bool Dashed { get; set; }

    public bool ArrowStart { get; set; }

    public bool ArrowEnd { get; set; }

    public string? Label { get; set; }

    public DiagramFileTextStyleDto? TextStyle { get; set; }
}

/// <summary>Attached ends carry a node id and optional side; loose ends carry x and y.</summary>
internal sealed class DiagramFileWireEndDto
{
    public string? NodeId { get; set; }

    public string? Side { get; set; }

    public double? X { get; set; }

    public double? Y { get; set; }
}

internal sealed class DiagramFileTextStyleDto
{
    public bool Bold { get; set; }

    public bool Italic { get; set; }

    public bool Underline { get; set; }

    public string? TextColor { get; set; }

    public string? FontFamily { get; set; }

    public double? FontSize { get; set; }
}

internal sealed class DiagramFileImageDto
{
    public string? Id { get; set; }

    public string? MimeType { get; set; }

    /// <summary>Encoded image bytes, written as base64.</summary>
    public byte[]? Data { get; set; }
}
