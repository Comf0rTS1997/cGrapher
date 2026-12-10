namespace CGrapher.Core.Model;

/// <summary>Font family and size shared by text targets, or mixed; a uniform null means every target follows the default.</summary>
public readonly record struct DiagramTextFontSummary(bool IsFamilyUniform, string? FontFamily, bool IsSizeUniform, double? FontSize)
{
    public static DiagramTextFontSummary Of(IReadOnlyList<DiagramTextStyle> styles)
    {
        ArgumentNullException.ThrowIfNull(styles);
        if (styles.Count == 0)
        {
            throw new ArgumentException("A font summary needs at least one text style.", nameof(styles));
        }

        var family = styles[0].FontFamily;
        var size = styles[0].FontSize;
        var isFamilyUniform = true;
        var isSizeUniform = true;
        for (var i = 1; i < styles.Count; i++)
        {
            isFamilyUniform &= string.Equals(styles[i].FontFamily, family, StringComparison.Ordinal);
            isSizeUniform &= styles[i].FontSize == size;
        }

        return new DiagramTextFontSummary(isFamilyUniform, isFamilyUniform ? family : null, isSizeUniform, isSizeUniform ? size : null);
    }
}
