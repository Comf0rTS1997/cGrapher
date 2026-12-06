using CGrapher.Core.Export;

namespace CGrapher.Core.Tests.Export;

/// <summary>Deterministic monospaced stand-in for the renderer's text layout.</summary>
internal sealed class ExportTestTextLayout : IExportTextLayout
{
    /// <summary>Character advance as a fraction of the font size.</summary>
    public const double CharWidthRatio = .5;

    public const double LineHeightRatio = 1.25;

    public const string Ellipsis = "…";

    private const char Space = ' ';
    private const char LineBreak = '\n';

    public List<ExportTextRequest> Requests { get; } = [];

    public static double CharWidth(double fontSize) => fontSize * CharWidthRatio;

    public static double LineHeight(double fontSize) => fontSize * LineHeightRatio;

    public ExportTextBlock Layout(ExportTextRequest request)
    {
        Requests.Add(request);
        var charWidth = CharWidth(request.Font.Size);
        var lineHeight = LineHeight(request.Font.Size);
        var texts = request.Text.Split(LineBreak).SelectMany(paragraph => Break(paragraph, request, charWidth)).ToArray();
        var lines = texts
            .Select((text, i) => new ExportTextLineMetrics(text, text.TrimEnd().Length * charWidth, i * lineHeight, lineHeight, (i * lineHeight) + request.Font.Size))
            .ToArray();
        return new ExportTextBlock(lines, lines.Max(line => line.Width), lines.Length * lineHeight);
    }

    private static IEnumerable<string> Break(string paragraph, ExportTextRequest request, double charWidth)
    {
        if (request.Wrapping == ExportTextWrapping.NoWrap)
        {
            return [paragraph];
        }

        var maxChars = Math.Max(1, (int)Math.Floor(request.MaxWidth / charWidth));
        if (request.Wrapping == ExportTextWrapping.NoWrapTrimmed)
        {
            return [paragraph.Length <= maxChars ? paragraph : paragraph[..(maxChars - 1)] + Ellipsis];
        }

        return Wrap(paragraph, maxChars);
    }

    private static List<string> Wrap(string paragraph, int maxChars)
    {
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var word in paragraph.Split(Space))
        {
            var candidate = current.Length == 0 ? word : current + Space + word;
            if (candidate.Length <= maxChars)
            {
                current = candidate;
                continue;
            }

            if (current.Length > 0)
            {
                lines.Add(current);
            }

            current = word;
            while (current.Length > maxChars)
            {
                lines.Add(current[..maxChars]);
                current = current[maxChars..];
            }
        }

        lines.Add(current);
        return lines;
    }
}
