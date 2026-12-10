using System.Diagnostics.CodeAnalysis;

namespace CGrapher.Core.Model;

/// <summary>Text formatting of a node or wire label; a null text colour means automatic and a null font family or size follows the app default.</summary>
public readonly record struct DiagramTextStyle(bool Bold, bool Italic, bool Underline, DiagramColor? TextColor)
{
    /// <summary>Smallest font size in world units a label or the app default may have.</summary>
    public const double MinFontSize = 8;

    /// <summary>Largest font size in world units a label or the app default may have.</summary>
    public const double MaxFontSize = 72;

    public static DiagramTextStyle Plain => default;

    public static DiagramTextStyle BoldOnly => new(true, false, false, null);

    /// <summary>Font family name, or null to follow the app default.</summary>
    public string? FontFamily { get; init; }

    /// <summary>Absolute font size in world units, or null to follow the app default for the text's role.</summary>
    public double? FontSize { get; init; }

    public static bool IsValidFontFamily([NotNullWhen(true)] string? family) => !string.IsNullOrWhiteSpace(family);

    public static bool IsValidFontSize(double size) => double.IsFinite(size) && size >= MinFontSize && size <= MaxFontSize;

    /// <summary>Clamps a finite size into <see cref="MinFontSize"/> to <see cref="MaxFontSize"/>; throws for NaN or infinity.</summary>
    public static double ClampFontSize(double size)
    {
        if (!double.IsFinite(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "Font size must be finite.");
        }

        return Math.Clamp(size, MinFontSize, MaxFontSize);
    }
}
