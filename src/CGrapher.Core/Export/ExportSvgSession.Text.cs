using System.Globalization;
using System.Text;
using System.Xml;

namespace CGrapher.Core.Export;

internal sealed partial class ExportSvgSession
{
    // Fonts with similar metrics on systems without the canvas font.
    private const string FontFallbacks = "'Segoe UI', system-ui, -apple-system, 'Helvetica Neue', Arial, sans-serif";
    private const char FontQuote = '\'';
    private const string MiddleAnchor = "middle";
    private const string PreserveSpace = "preserve";
    private const string ItalicStyle = "italic";
    private const string UnderlineDecoration = "underline";

    private void WriteText(ExportTextPrimitive text)
    {
        if (options.TextMode == ExportTextMode.Outlines)
        {
            WriteTextOutlines(text);
            return;
        }

        var clipId = text.Clip is { } clip ? DefineClip(clip) : null;
        StartElement("text");
        FontAttributes(text.Font);
        FillAttributes(text.Color);
        if (text.Alignment == ExportTextAlignment.Center)
        {
            writer.WriteAttributeString("text-anchor", MiddleAnchor);
        }

        ClipAttribute(clipId);
        writer.WriteAttributeString("xml", "space", XmlNamespace, PreserveSpace);
        foreach (var line in text.Lines)
        {
            // Centred lines anchor on their middle, so they stay centred when a viewer substitutes the font.
            var x = text.Alignment == ExportTextAlignment.Center ? line.Box.X + (line.Box.Width * Half) : line.Box.X;
            writer.WriteStartElement("tspan", SvgNamespace);
            Attribute("x", x);
            Attribute("y", line.Baseline);
            writer.WriteString(Sanitize(line.Text));
            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }

    private void WriteTextOutlines(ExportTextPrimitive text)
    {
        var clipId = text.Clip is { } clip ? DefineClip(clip) : null;
        StartElement("g");
        FillAttributes(text.Color);
        ClipAttribute(clipId);
        foreach (var line in text.Lines)
        {
            var outline = glyphOutlines.LineOutline(line.Text, text.Font);
            if (outline.Commands.Count == 0)
            {
                continue;
            }

            StartElement("path");
            writer.WriteAttributeString("transform", $"translate({Number(line.Origin.X)} {Number(line.Origin.Y)})");
            writer.WriteAttributeString("d", PathData(outline));
            writer.WriteEndElement();
        }

        writer.WriteWhitespace(NewLine);
        writer.WriteEndElement();
    }

    private void FontAttributes(ExportFont font)
    {
        var family = font.Family.Replace(FontQuote.ToString(), string.Empty, StringComparison.Ordinal);
        writer.WriteAttributeString("font-family", $"{FontQuote}{Sanitize(family)}{FontQuote}, {FontFallbacks}");
        Attribute("font-size", font.Size);
        if (font.Weight != ExportFont.NormalWeight)
        {
            writer.WriteAttributeString("font-weight", font.Weight.ToString(CultureInfo.InvariantCulture));
        }

        if (font.Italic)
        {
            writer.WriteAttributeString("font-style", ItalicStyle);
        }

        if (font.Underline)
        {
            writer.WriteAttributeString("text-decoration", UnderlineDecoration);
        }
    }

    // XML 1.0 cannot hold most control characters, and a line break inside a line would render as a space.
    private static string Sanitize(string text)
    {
        var output = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], c))
            {
                output.Append(c).Append(text[++i]);
                continue;
            }

            if (XmlConvert.IsXmlChar(c) && c is not ('\r' or '\n'))
            {
                output.Append(c);
            }
        }

        return output.ToString();
    }
}
