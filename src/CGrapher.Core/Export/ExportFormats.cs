using CGrapher.Core.Model;

namespace CGrapher.Core.Export;

/// <summary>Metadata of every export format.</summary>
public static class ExportFormats
{
    // Indexed by ExportFormat.
    private static readonly ExportFormatInfo[] infos =
    [
        new(ExportFormat.Png, "PNG image", ".png", DiagramImageFormat.PngMimeType, true, true, false, false),
        new(ExportFormat.Jpeg, "JPEG image", ".jpg", DiagramImageFormat.JpegMimeType, true, false, false, true),
        new(ExportFormat.Bmp, "BMP image", ".bmp", "image/bmp", true, false, false, false),
        new(ExportFormat.Tiff, "TIFF image", ".tiff", "image/tiff", true, true, false, false),
        new(ExportFormat.Gif, "GIF image", ".gif", "image/gif", true, true, true, false),
        new(ExportFormat.Svg, "SVG vector image", ".svg", "image/svg+xml", false, true, false, false),
        new(ExportFormat.Pdf, "PDF document", ".pdf", "application/pdf", false, true, false, false),
    ];

    // Extensions other programs commonly use for the same formats.
    private static readonly Dictionary<string, ExportFormat> extensionAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpeg"] = ExportFormat.Jpeg,
        [".tif"] = ExportFormat.Tiff,
    };

    /// <summary>Every format in dialog order.</summary>
    public static IReadOnlyList<ExportFormatInfo> All { get; } = Array.AsReadOnly(infos);

    public static ExportFormatInfo Get(ExportFormat format)
    {
        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown export format.");
        }

        return infos[(int)format];
    }

    /// <summary>Format of a file extension such as ".PNG" or ".tif" (case-insensitive), or null when none matches.</summary>
    public static ExportFormat? FromExtension(string extension)
    {
        ArgumentNullException.ThrowIfNull(extension);
        foreach (var info in infos)
        {
            if (string.Equals(info.FileExtension, extension, StringComparison.OrdinalIgnoreCase))
            {
                return info.Format;
            }
        }

        return extensionAliases.TryGetValue(extension, out var alias) ? alias : null;
    }
}
