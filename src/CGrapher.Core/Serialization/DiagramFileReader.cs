using System.Globalization;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Sections;

namespace CGrapher.Core.Serialization;

/// <summary>Validates file DTOs and builds a document, failing with a precise message on the first problem.</summary>
internal static class DiagramFileReader
{
    private const int FirstVersion = 1;
    private const string NodesPath = "$.nodes";
    private const string WiresPath = "$.wires";

    public static DiagramDocument Read(DiagramFileDocumentDto? file, int currentVersion)
    {
        if (file is null)
        {
            throw Fail("$", "the file contains no diagram");
        }

        ReadVersion(file.Version, currentVersion);
        var nodeDtos = file.Nodes ?? throw Fail(NodesPath, "the 'nodes' array is missing");
        var wireDtos = file.Wires ?? throw Fail(WiresPath, "the 'wires' array is missing");
        var document = new DiagramDocument();
        var images = ReadImages(file.Images);
        var objectIds = new HashSet<string>(StringComparer.Ordinal);
        var nodes = nodeDtos.Select((dto, i) => ReadNode(dto, Path(NodesPath, i), images, objectIds)).ToList();
        ValidateParents(nodes);
        AddUsedImages(nodes, images, document);
        foreach (var node in nodes)
        {
            document.AddNode(node);
        }

        for (var i = 0; i < wireDtos.Count; i++)
        {
            document.AddWire(ReadWire(wireDtos[i], Path(WiresPath, i), document, objectIds));
        }

        document.SetCustomColors(ReadCustomColors(file.CustomColors));
        document.ObserveExistingIds();
        if (nodeDtos.Any(dto => dto is { HasParentId: false }))
        {
            new SectionHierarchy(document).ReparentAll();
        }

        return document;
    }

    private static void ReadVersion(int? version, int currentVersion)
    {
        if (version is not { } value)
        {
            throw Fail("$.version", "the 'version' number is missing");
        }

        if (value < FirstVersion || value > currentVersion)
        {
            throw Fail("$.version", $"version {value} is not supported (expected {FirstVersion} to {currentVersion})");
        }
    }

    private static Dictionary<string, DiagramImage> ReadImages(List<DiagramFileImageDto?>? images)
    {
        var result = new Dictionary<string, DiagramImage>(StringComparer.Ordinal);
        if (images is null)
        {
            return result;
        }

        for (var i = 0; i < images.Count; i++)
        {
            var path = Path("$.images", i);
            var image = ReadImage(images[i], path);
            if (!result.TryAdd(image.Id, image))
            {
                throw Fail(path + ".id", $"image id '{image.Id}' is used twice");
            }
        }

        return result;
    }

    // Only the header is read, so an oversized or mislabelled image is rejected before anything decodes it.
    private static DiagramImage ReadImage(DiagramFileImageDto? dto, string path)
    {
        if (dto is null)
        {
            throw Fail(path, "the entry is null");
        }

        var id = RequireText(dto.Id, path + ".id");
        var mimeType = RequireText(dto.MimeType, path + ".mimeType");
        if (dto.Data is not { Length: > 0 } data)
        {
            throw Fail(path + ".data", "the image data is missing");
        }

        if (DiagramImageFormat.FindProblem(data, mimeType) is { } problem)
        {
            throw Fail(path, problem);
        }

        return new DiagramImage(id, mimeType, data);
    }

    // Images no node shows are dropped, since the fresh history after loading can never bring them back.
    private static void AddUsedImages(List<DiagramNode> nodes, Dictionary<string, DiagramImage> images, DiagramDocument document)
    {
        foreach (var imageId in nodes.Select(node => node.ImageId).OfType<string>().Distinct(StringComparer.Ordinal))
        {
            document.AddImage(images[imageId]);
        }
    }

    private static DiagramNode ReadNode(DiagramFileNodeDto? dto, string path, Dictionary<string, DiagramImage> images, HashSet<string> objectIds)
    {
        if (dto is null)
        {
            throw Fail(path, "the entry is null");
        }

        var id = RequireUniqueId(dto.Id, path, objectIds);
        if (dto.ImageId is { } imageId && !images.ContainsKey(imageId))
        {
            throw Fail(path + ".imageId", $"image '{imageId}' is not in the file");
        }

        return new DiagramNode
        {
            Id = id,
            Kind = RequireEnum<DiagramNodeKind>(dto.Kind, path + ".kind"),
            X = RequireFinite(dto.X, path + ".x"),
            Y = RequireFinite(dto.Y, path + ".y"),
            Width = RequirePositive(dto.Width, path + ".width"),
            Height = RequirePositive(dto.Height, path + ".height"),
            Label = dto.Label ?? string.Empty,
            Color = RequireColor(dto.Color, path + ".color"),
            ParentId = dto.ParentId,
            TextStyle = ReadTextStyle(dto.TextStyle, path + ".textStyle"),
            ImageId = dto.ImageId,
            ImageMode = dto.ImageMode is null ? DiagramImageMode.Icon : RequireEnum<DiagramImageMode>(dto.ImageMode, path + ".imageMode"),
        };
    }

    private static void ValidateParents(List<DiagramNode> nodes)
    {
        var byId = nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        for (var i = 0; i < nodes.Count; i++)
        {
            ValidateParentLink(nodes[i], byId, ParentPath(i));
        }

        for (var i = 0; i < nodes.Count; i++)
        {
            ValidateAncestry(nodes[i], byId, ParentPath(i));
        }
    }

    private static void ValidateParentLink(DiagramNode node, Dictionary<string, DiagramNode> byId, string path)
    {
        if (node.ParentId is not { } parentId)
        {
            return;
        }

        if (!byId.TryGetValue(parentId, out var parent))
        {
            throw Fail(path, $"parent '{parentId}' does not exist");
        }

        if (!parent.IsSection)
        {
            throw Fail(path, $"parent '{parentId}' is not a section");
        }
    }

    private static void ValidateAncestry(DiagramNode node, Dictionary<string, DiagramNode> byId, string path)
    {
        HashSet<string> visited = [node.Id];
        for (var parentId = node.ParentId; parentId is not null; parentId = byId[parentId].ParentId)
        {
            if (!visited.Add(parentId))
            {
                throw Fail(path, $"the parent chain of '{node.Id}' forms a cycle");
            }

            if (visited.Count > SectionHierarchy.MaxDepth + 1)
            {
                throw Fail(path, $"sections are nested deeper than {SectionHierarchy.MaxDepth} levels");
            }
        }
    }

    private static DiagramWire ReadWire(DiagramFileWireDto? dto, string path, DiagramDocument document, HashSet<string> objectIds)
    {
        if (dto is null)
        {
            throw Fail(path, "the entry is null");
        }

        var id = RequireUniqueId(dto.Id, path, objectIds);
        var width = RequireFinite(dto.Width, path + ".width");
        if (width < DiagramWire.MinWidth || width > DiagramWire.MaxWidth)
        {
            throw Fail(path + ".width", $"width {width.ToString(CultureInfo.InvariantCulture)} is outside {DiagramWire.MinWidth} to {DiagramWire.MaxWidth}");
        }

        return new DiagramWire
        {
            Id = id,
            From = ReadEnd(dto.From, path + ".from", document),
            To = ReadEnd(dto.To, path + ".to", document),
            Routing = RequireEnum<DiagramRouting>(dto.Routing, path + ".routing"),
            Color = RequireColor(dto.Color, path + ".color"),
            Width = width,
            Dashed = dto.Dashed,
            ArrowStart = dto.ArrowStart,
            ArrowEnd = dto.ArrowEnd,
            Label = dto.Label ?? string.Empty,
            TextStyle = ReadTextStyle(dto.TextStyle, path + ".textStyle"),
        };
    }

    private static DiagramWireEnd ReadEnd(DiagramFileWireEndDto? dto, string path, DiagramDocument document)
    {
        if (dto is null)
        {
            throw Fail(path, "the wire end is missing");
        }

        if (dto.NodeId is not { } nodeId)
        {
            return new DiagramWireEnd.Loose(new(RequireFinite(dto.X, path + ".x"), RequireFinite(dto.Y, path + ".y")));
        }

        var node = document.FindNode(nodeId) ?? throw Fail(path + ".nodeId", $"node '{nodeId}' does not exist");
        if (node.IsSection)
        {
            throw Fail(path + ".nodeId", $"wires cannot attach to section '{nodeId}'");
        }

        DiagramPortSide? side = dto.Side is null ? null : RequireEnum<DiagramPortSide>(dto.Side, path + ".side");
        return new DiagramWireEnd.Attached(nodeId, side);
    }

    private static List<DiagramColor> ReadCustomColors(List<string?>? colors)
    {
        var result = new List<DiagramColor>();
        if (colors is null)
        {
            return result;
        }

        for (var i = 0; i < colors.Count; i++)
        {
            if (!PaletteRgb.TryParse(colors[i], out var rgb))
            {
                throw Fail(Path("$.customColors", i), $"'{colors[i]}' is not a #rrggbb colour");
            }

            result.Add(DiagramColor.FromRgb(rgb));
        }

        return result;
    }

    private static DiagramTextStyle ReadTextStyle(DiagramFileTextStyleDto? dto, string path)
    {
        if (dto is null)
        {
            return DiagramTextStyle.Plain;
        }

        DiagramColor? textColor = dto.TextColor is null ? null : RequireColor(dto.TextColor, path + ".textColor");
        return new DiagramTextStyle(dto.Bold, dto.Italic, dto.Underline, textColor)
        {
            FontFamily = dto.FontFamily is null ? null : RequireText(dto.FontFamily, path + ".fontFamily"),
            FontSize = dto.FontSize is null ? null : RequireFontSize(dto.FontSize, path + ".fontSize"),
        };
    }

    private static double RequireFontSize(double? value, string path)
    {
        var size = RequireFinite(value, path);
        if (!DiagramTextStyle.IsValidFontSize(size))
        {
            throw Fail(path, $"font size {size.ToString(CultureInfo.InvariantCulture)} is outside {DiagramTextStyle.MinFontSize} to {DiagramTextStyle.MaxFontSize}");
        }

        return size;
    }

    private static string RequireUniqueId(string? id, string path, HashSet<string> objectIds)
    {
        var value = RequireText(id, path + ".id");
        if (!objectIds.Add(value))
        {
            throw Fail(path + ".id", $"id '{value}' is used twice");
        }

        return value;
    }

    private static string RequireText(string? text, string path) =>
        string.IsNullOrWhiteSpace(text) ? throw Fail(path, "the value is missing or empty") : text;

    private static double RequireFinite(double? value, string path) => value switch
    {
        null => throw Fail(path, "the number is missing"),
        { } number when !double.IsFinite(number) => throw Fail(path, "the number is not finite"),
        { } number => number,
    };

    private static double RequirePositive(double? value, string path)
    {
        var number = RequireFinite(value, path);
        return number > 0 ? number : throw Fail(path, "the size must be greater than zero");
    }

    private static DiagramColor RequireColor(string? text, string path) =>
        DiagramColor.TryParse(text, out var color) ? color : throw Fail(path, $"'{text}' is not a palette colour name or #rrggbb");

    private static T RequireEnum<T>(string? text, string path)
        where T : struct, Enum =>
        DiagramFileNames.TryParse<T>(text, out var value) ? value : throw Fail(path, $"'{text}' is not one of: {DiagramFileNames.Allowed<T>()}");

    private static string Path(string array, int index) => string.Create(CultureInfo.InvariantCulture, $"{array}[{index}]");

    private static string ParentPath(int nodeIndex) => Path(NodesPath, nodeIndex) + ".parentId";

    private static DiagramFileException Fail(string path, string problem) => new($"Invalid diagram file at {path}: {problem}.");
}
