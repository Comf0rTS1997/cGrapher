namespace CGrapher.Core.Export;

/// <summary>Display name, file type and capabilities of one export format; one-bit transparency (GIF) gives soft edges a hard fringe.</summary>
public sealed record ExportFormatInfo(
    ExportFormat Format,
    string DisplayName,
    string FileExtension,
    string MimeType,
    bool IsRaster,
    bool SupportsTransparency,
    bool HasOneBitTransparency,
    bool HasQuality);
