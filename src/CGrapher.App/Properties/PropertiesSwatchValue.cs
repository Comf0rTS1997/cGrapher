using CGrapher.Core.Model;

namespace CGrapher.App.Properties;

/// <summary>The colour shared by every target, or mixed; a uniform null colour means automatic text.</summary>
public readonly record struct PropertiesSwatchValue(bool IsUniform, DiagramColor? Color)
{
    // Two distinct colours already make the targets mixed, so no more need to be read.
    private const int MixedCount = 2;

    public static PropertiesSwatchValue Of(DiagramColor? color) => new(true, color);

    public static PropertiesSwatchValue FromColors(IEnumerable<DiagramColor?> colors)
    {
        var distinct = colors.Distinct().Take(MixedCount).ToArray();
        return distinct.Length == 1 ? Of(distinct[0]) : new PropertiesSwatchValue(false, null);
    }
}
