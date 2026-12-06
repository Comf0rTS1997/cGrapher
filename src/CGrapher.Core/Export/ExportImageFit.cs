namespace CGrapher.Core.Export;

/// <summary>How an image fills its box: Meet shows it whole and centred, Slice covers the box and crops the rest (SVG preserveAspectRatio xMidYMid).</summary>
public enum ExportImageFit
{
    Meet,
    Slice,
}
