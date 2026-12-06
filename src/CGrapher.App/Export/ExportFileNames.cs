using CGrapher.Core.Export;
using CGrapher.Core.Serialization;

namespace CGrapher.App.Export;

/// <summary>Names derived from the open document: the suggested export file name and the default PDF title.</summary>
public static class ExportFileNames
{
    /// <summary>The document's display name without the diagram extension, such as "order-pipeline" for "order-pipeline.cgraph".</summary>
    public static string DocumentName(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        var extension = DiagramFileSerializer.FileExtension;
        var trimmed = displayName.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? displayName[..^extension.Length] : displayName;
        return trimmed.Length > 0 ? trimmed : displayName;
    }

    /// <summary>File name the save dialog suggests: the document name with the format's extension.</summary>
    public static string Suggested(string displayName, ExportFormatInfo format)
    {
        ArgumentNullException.ThrowIfNull(format);
        return DocumentName(displayName) + format.FileExtension;
    }
}
