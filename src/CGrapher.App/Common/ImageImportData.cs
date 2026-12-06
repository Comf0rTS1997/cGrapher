namespace CGrapher.App.Common;

/// <summary>Encoded, downscaled image ready for <c>DiagramEditor.AddImage</c>, with its pixel size and source file name.</summary>
public sealed record ImageImportData(ReadOnlyMemory<byte> Data, string MimeType, int PixelWidth, int PixelHeight, string FileName);
