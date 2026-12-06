namespace CGrapher.Core.Export;

/// <summary>Laid-out text: lines top to bottom, the widest line's width and the sum of the line heights.</summary>
public sealed record ExportTextBlock(IReadOnlyList<ExportTextLineMetrics> Lines, double Width, double Height);
