namespace CGrapher.App.Export;

/// <summary>Size of the export dialog's preview area in DIPs and the display scale it is shown at, so the preview renders sharp.</summary>
public readonly record struct ExportPreviewArea(double Width, double Height, double RasterizationScale)
{
    /// <summary>Gets whether the area has room to show anything.</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;
}
