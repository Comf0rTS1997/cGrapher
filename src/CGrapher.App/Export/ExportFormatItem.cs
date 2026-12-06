using CGrapher.Core.Export;

namespace CGrapher.App.Export;

/// <summary>One entry of the export dialog's format list.</summary>
public sealed record ExportFormatItem(ExportFormat Format, string Name, string Description);
