namespace CGrapher.Core.Export;

/// <summary>Laid-out line: the text drawn (ellipsis included when trimmed), its width without trailing whitespace, and its top, height and baseline relative to the block top.</summary>
public readonly record struct ExportTextLineMetrics(string Text, double Width, double Top, double Height, double Baseline);
