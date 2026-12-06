namespace CGrapher.Core.Export;

/// <summary>Font of a text primitive; Size is in world units.</summary>
public sealed record ExportFont(string Family, double Size, int Weight, bool Italic, bool Underline)
{
    public const int NormalWeight = 400;

    /// <summary>Weight of bold labels: the canvas draws bold as semibold.</summary>
    public const int SemiBoldWeight = 600;
}
