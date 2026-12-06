namespace CGrapher.Core.Export;

/// <summary>Text to lay out; MaxWidth is infinite for single lines that never wrap.</summary>
public sealed record ExportTextRequest(string Text, ExportFont Font, double MaxWidth, ExportTextWrapping Wrapping);
