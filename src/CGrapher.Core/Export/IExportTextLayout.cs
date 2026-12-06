namespace CGrapher.Core.Export;

/// <summary>Line breaking and measurement from the renderer, so exported labels wrap exactly like the canvas.</summary>
public interface IExportTextLayout
{
    /// <summary>Lays the text out left-aligned from the block's top-left; the scene builder aligns the lines itself.</summary>
    ExportTextBlock Layout(ExportTextRequest request);
}
