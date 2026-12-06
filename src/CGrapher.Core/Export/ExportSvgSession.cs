using System.Globalization;
using System.Xml;
using CGrapher.Core.Geometry;
using CGrapher.Core.Sections;

namespace CGrapher.Core.Export;

/// <summary>State of writing one SVG document: the XML writer, element ids and shared clip paths.</summary>
internal sealed partial class ExportSvgSession
{
    private const string SvgNamespace = "http://www.w3.org/2000/svg";
    private const string XlinkNamespace = "http://www.w3.org/1999/xlink";
    private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";
    private const string SvgVersion = "1.1";
    private const string NewLine = "\n";
    private const string ClipIdPrefix = "clip";
    private const string DotsIdPrefix = "dots";
    private const double Half = .5;
    private const string MeetFit = "xMidYMid meet";
    private const string SliceFit = "xMidYMid slice";
    private const string UserSpaceUnits = "userSpaceOnUse";

    private readonly XmlWriter writer;
    private readonly ExportSvgOptions options;
    private readonly IExportGlyphOutlines glyphOutlines;
    private readonly Dictionary<GeoRect, string> sectionClipIds = [];
    private int nextId = 1;

    public ExportSvgSession(XmlWriter writer, ExportSvgOptions options, IExportGlyphOutlines glyphOutlines)
    {
        this.writer = writer;
        this.options = options;
        this.glyphOutlines = glyphOutlines;
    }

    public void WriteDocument(ExportScene scene)
    {
        writer.WriteStartDocument();
        writer.WriteWhitespace(NewLine);
        writer.WriteStartElement("svg", SvgNamespace);
        writer.WriteAttributeString("xmlns", "xlink", null, XlinkNamespace);
        writer.WriteAttributeString("version", SvgVersion);
        Attribute("width", scene.Width);
        Attribute("height", scene.Height);
        writer.WriteAttributeString("viewBox", $"0 0 {Number(scene.Width)} {Number(scene.Height)}");
        foreach (var primitive in scene.Primitives)
        {
            WritePrimitive(primitive);
        }

        writer.WriteWhitespace(NewLine);
        writer.WriteEndElement();
        writer.WriteWhitespace(NewLine);
        writer.WriteEndDocument();
    }

    private void WritePrimitive(ExportPrimitive primitive)
    {
        switch (primitive)
        {
            case ExportRectPrimitive rect:
                WriteRect(rect);
                break;
            case ExportPathPrimitive path:
                WritePath(path);
                break;
            case ExportTextPrimitive text:
                WriteText(text);
                break;
            case ExportImagePrimitive image:
                WriteImage(image);
                break;
            case ExportDotGridPrimitive grid:
                WriteDotGrid(grid);
                break;
            case ExportClipGroupPrimitive group:
                WriteClipGroup(group);
                break;
            default:
                throw new InvalidOperationException($"Unsupported export primitive {primitive.GetType().Name}.");
        }
    }

    private void WriteRect(ExportRectPrimitive rect)
    {
        StartElement("rect");
        RectAttributes(rect.Rect);
        if (rect.CornerRadius > 0)
        {
            Attribute("rx", rect.CornerRadius);
            Attribute("ry", rect.CornerRadius);
        }

        FillAttributes(rect.Fill);
        StrokeAttributes(rect.Stroke);
        writer.WriteEndElement();
    }

    private void WritePath(ExportPathPrimitive path)
    {
        StartElement("path");
        writer.WriteAttributeString("d", PathData(path.Path));
        FillAttributes(path.Fill);
        StrokeAttributes(path.Stroke);
        writer.WriteEndElement();
    }

    private void WriteImage(ExportImagePrimitive image)
    {
        if (!options.EmbedImages)
        {
            return;
        }

        var clipId = image.Clip is { } clip ? DefineClip(clip) : null;
        StartElement("image");
        RectAttributes(image.Box);
        writer.WriteAttributeString("preserveAspectRatio", image.Fit == ExportImageFit.Meet ? MeetFit : SliceFit);
        ClipAttribute(clipId);
        writer.WriteAttributeString("xlink", "href", XlinkNamespace, $"data:{image.MimeType};base64,{Convert.ToBase64String(image.Data.Span)}");
        writer.WriteEndElement();
    }

    // Dots sit half a step inside the pattern tile, as in CanvasDotGrid, so no tile edge cuts one.
    private void WriteDotGrid(ExportDotGridPrimitive grid)
    {
        var id = NextId(DotsIdPrefix);
        var inset = grid.Spacing * Half;
        StartElement("defs");
        StartElement("pattern");
        writer.WriteAttributeString("id", id);
        writer.WriteAttributeString("patternUnits", UserSpaceUnits);
        RectAttributes(new GeoRect(grid.MajorOrigin.X - inset, grid.MajorOrigin.Y - inset, grid.Spacing * grid.DotsPerMajor, grid.Spacing * grid.DotsPerMajor));
        for (var row = 0; row < grid.DotsPerMajor; row++)
        {
            for (var column = 0; column < grid.DotsPerMajor; column++)
            {
                WriteCircle(new GeoPoint(inset + (column * grid.Spacing), inset + (row * grid.Spacing)), grid.MinorRadius, grid.MinorColor);
            }
        }

        WriteCircle(new GeoPoint(inset, inset), grid.MajorRadius, grid.MajorColor);
        writer.WriteEndElement();
        writer.WriteEndElement();
        StartElement("rect");
        RectAttributes(grid.Area);
        writer.WriteAttributeString("fill", Reference(id));
        writer.WriteEndElement();
    }

    private void WriteCircle(GeoPoint center, double radius, ExportColor color)
    {
        StartElement("circle");
        Attribute("cx", center.X);
        Attribute("cy", center.Y);
        Attribute("r", radius);
        FillAttributes(color);
        writer.WriteEndElement();
    }

    // One nested group per ancestor section, so the shape is clipped to the intersection of all of them.
    private void WriteClipGroup(ExportClipGroupPrimitive group)
    {
        var ids = group.Clip.Rects.Select(DefineSectionClip).ToArray();
        foreach (var id in ids)
        {
            StartElement("g");
            ClipAttribute(id);
        }

        foreach (var child in group.Children)
        {
            WritePrimitive(child);
        }

        foreach (var _ in ids)
        {
            writer.WriteWhitespace(NewLine);
            writer.WriteEndElement();
        }
    }

    // Sections clip many shapes, so each section's clip path is written once and shared.
    private string DefineSectionClip(GeoRect rect)
    {
        if (!sectionClipIds.TryGetValue(rect, out var id))
        {
            id = DefineClip(SectionClipPath.Outline(rect));
            sectionClipIds.Add(rect, id);
        }

        return id;
    }

    private string DefineClip(GeoPath path)
    {
        var id = NextId(ClipIdPrefix);
        StartElement("defs");
        writer.WriteStartElement("clipPath", SvgNamespace);
        writer.WriteAttributeString("id", id);
        writer.WriteStartElement("path", SvgNamespace);
        writer.WriteAttributeString("d", PathData(path));
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();
        return id;
    }

    private string DefineClip(GeoRect rect)
    {
        var id = NextId(ClipIdPrefix);
        StartElement("defs");
        writer.WriteStartElement("clipPath", SvgNamespace);
        writer.WriteAttributeString("id", id);
        writer.WriteStartElement("rect", SvgNamespace);
        RectAttributes(rect);
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();
        return id;
    }

    private string NextId(string prefix) => prefix + (nextId++).ToString(CultureInfo.InvariantCulture);

    /// <summary>Starts an element on a new line; never used inside text, where the line break would render.</summary>
    private void StartElement(string name)
    {
        writer.WriteWhitespace(NewLine);
        writer.WriteStartElement(name, SvgNamespace);
    }
}
