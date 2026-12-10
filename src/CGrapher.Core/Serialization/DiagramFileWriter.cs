using CGrapher.Core.Model;

namespace CGrapher.Core.Serialization;

/// <summary>Maps a document to the file DTOs, keeping only images that nodes still use.</summary>
internal static class DiagramFileWriter
{
    public static DiagramFileDocumentDto Write(DiagramDocument document, int version)
    {
        var usedImageIds = document.Nodes
            .Select(node => node.ImageId)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return new DiagramFileDocumentDto
        {
            Version = version,
            Nodes = [.. document.Nodes.Select(WriteNode)],
            Wires = [.. document.Wires.Select(WriteWire)],
            Images = [.. usedImageIds.Select(id => WriteImage(document.Images[id]))],
            CustomColors = [.. document.CustomColors.Select(color => color.ToString())],
        };
    }

    private static DiagramFileNodeDto WriteNode(DiagramNode node) => new()
    {
        Id = node.Id,
        Kind = DiagramFileNames.Of(node.Kind),
        X = node.X,
        Y = node.Y,
        Width = node.Width,
        Height = node.Height,
        Label = node.Label,
        Color = node.Color.ToString(),
        ParentId = node.ParentId,
        TextStyle = WriteTextStyle(node.TextStyle),
        ImageId = node.ImageId,
        ImageMode = DiagramFileNames.Of(node.ImageMode),
    };

    private static DiagramFileWireDto WriteWire(DiagramWire wire) => new()
    {
        Id = wire.Id,
        From = WriteEnd(wire.From),
        To = WriteEnd(wire.To),
        Routing = DiagramFileNames.Of(wire.Routing),
        Color = wire.Color.ToString(),
        Width = wire.Width,
        Dashed = wire.Dashed,
        ArrowStart = wire.ArrowStart,
        ArrowEnd = wire.ArrowEnd,
        Label = wire.Label,
        TextStyle = WriteTextStyle(wire.TextStyle),
    };

    private static DiagramFileWireEndDto WriteEnd(DiagramWireEnd end) => end switch
    {
        DiagramWireEnd.Attached attached => WriteAttachedEnd(attached),
        DiagramWireEnd.Loose loose => WriteLooseEnd(loose),
        _ => throw new InvalidOperationException($"Unsupported wire end {end.GetType().Name}."),
    };

    private static DiagramFileWireEndDto WriteAttachedEnd(DiagramWireEnd.Attached end) => new()
    {
        NodeId = end.NodeId,
        Side = end.Side is { } side ? DiagramFileNames.Of(side) : null,
    };

    private static DiagramFileWireEndDto WriteLooseEnd(DiagramWireEnd.Loose end) => new()
    {
        X = end.Point.X,
        Y = end.Point.Y,
    };

    private static DiagramFileTextStyleDto WriteTextStyle(DiagramTextStyle style) => new()
    {
        Bold = style.Bold,
        Italic = style.Italic,
        Underline = style.Underline,
        TextColor = style.TextColor?.ToString(),
        FontFamily = style.FontFamily,
        FontSize = style.FontSize,
    };

    private static DiagramFileImageDto WriteImage(DiagramImage image) => new()
    {
        Id = image.Id,
        MimeType = image.MimeType,
        Data = image.Data.ToArray(),
    };
}
