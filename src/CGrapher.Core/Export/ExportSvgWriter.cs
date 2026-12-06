using System.Text;
using System.Xml;

namespace CGrapher.Core.Export;

/// <summary>Writes an export scene as a standalone SVG 1.1 document.</summary>
public sealed class ExportSvgWriter
{
    private const string NewLine = "\n";

    private readonly IExportGlyphOutlines glyphOutlines;

    /// <summary>The glyph outlines are only asked for when the options draw text as outlines.</summary>
    public ExportSvgWriter(IExportGlyphOutlines glyphOutlines)
    {
        ArgumentNullException.ThrowIfNull(glyphOutlines);
        this.glyphOutlines = glyphOutlines;
    }

    public string Write(ExportScene scene, ExportSvgOptions options)
    {
        using var stream = new MemoryStream();
        Write(scene, options, stream);
        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }

    /// <summary>Writes UTF-8 without a byte order mark and leaves the stream open.</summary>
    public void Write(ExportScene scene, ExportSvgOptions options, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(stream);
        var problems = new List<ExportProblem>();
        options.Validate(problems);
        if (problems.Count > 0)
        {
            throw new ExportException(problems);
        }

        // No automatic indentation: whitespace inside <text> would render, so line breaks are written only between elements.
        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            Indent = false,
            NewLineChars = NewLine,
            CloseOutput = false,
        };
        using var writer = XmlWriter.Create(stream, settings);
        new ExportSvgSession(writer, options, glyphOutlines).WriteDocument(scene);
    }
}
