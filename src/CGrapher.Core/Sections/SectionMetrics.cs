namespace CGrapher.Core.Sections;

/// <summary>Section sizes and styling from the approved design.</summary>
public static class SectionMetrics
{
    /// <summary>Smallest width or height of a section.</summary>
    public const double MinSize = 80;

    /// <summary>Margin around wrapped content on the left, right and bottom.</summary>
    public const double WrapPadding = 40;

    /// <summary>Space above wrapped content, leaving room for the title.</summary>
    public const double WrapHeader = 56;

    public const double CornerRadius = 10;

    public const double FillOpacity = .55;

    public const double StrokeOpacity = .4;

    /// <summary>Default name prefix; new sections are numbered after it.</summary>
    public const string NamePrefix = "Section";
}
