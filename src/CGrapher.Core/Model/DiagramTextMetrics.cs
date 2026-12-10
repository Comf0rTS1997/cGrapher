namespace CGrapher.Core.Model;

/// <summary>Label fonts and chip sizes for one app default font: text following it keeps its role's design ratio, explicit sizes stay absolute.</summary>
public sealed class DiagramTextMetrics
{
    /// <summary>Design font family; the app maps it to an installed family.</summary>
    public const string DefaultFontFamily = "Segoe UI Variable Text";

    /// <summary>Design shape label size, the default font size until the user picks another.</summary>
    public const double DefaultFontSize = 14;

    // Design sizes at the default shape label size; the app reads them only through this class.
    private const double DesignTextNodeFontSize = 16;
    private const double DesignChipFontSize = 12;
    private const double DesignWireChipHeight = 18;
    private const double DesignWireChipPaddingX = 6;
    private const double DesignSectionChipHeight = 22;
    private const double DesignSectionChipPaddingX = 8;

    private readonly DiagramTextChip defaultWireChip;

    public DiagramTextMetrics(string defaultFamily, double defaultSize)
    {
        if (!DiagramTextStyle.IsValidFontFamily(defaultFamily))
        {
            throw new ArgumentException("The default font family must not be empty.", nameof(defaultFamily));
        }

        if (!DiagramTextStyle.IsValidFontSize(defaultSize))
        {
            throw new ArgumentOutOfRangeException(nameof(defaultSize), defaultSize, $"The default font size must be within {DiagramTextStyle.MinFontSize} to {DiagramTextStyle.MaxFontSize}.");
        }

        DefaultFamily = defaultFamily;
        DefaultSize = defaultSize;
        TextNodeSize = Scaled(DesignTextNodeFontSize);
        ChipSize = Scaled(DesignChipFontSize);
        defaultWireChip = WireChipOf(ChipSize);
        SectionChip = new DiagramTextChip(ChipSize, ChipScaled(ChipSize, DesignSectionChipHeight), ChipScaled(ChipSize, DesignSectionChipPaddingX));
    }

    public static DiagramTextMetrics Default { get; } = new(DefaultFontFamily, DefaultFontSize);

    /// <summary>Family of text without a family of its own.</summary>
    public string DefaultFamily { get; }

    /// <summary>Size of shape labels without a size of their own; the other roles scale from it.</summary>
    public double DefaultSize { get; }

    /// <summary>Size of text nodes without a size of their own.</summary>
    public double TextNodeSize { get; }

    /// <summary>Font size of wire label and section title chips without a size of their own.</summary>
    public double ChipSize { get; }

    /// <summary>Section title chip in screen DIPs; sections take no font of their own, so it always follows the default.</summary>
    public DiagramTextChip SectionChip { get; }

    /// <summary>Label role of the node: section title, text node or shape label.</summary>
    public static DiagramTextRole RoleOf(DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Kind switch
        {
            DiagramNodeKind.Section => DiagramTextRole.SectionTitle,
            DiagramNodeKind.Text => DiagramTextRole.TextNode,
            _ => DiagramTextRole.ShapeLabel,
        };
    }

    /// <summary>Size of text in the role that follows the default.</summary>
    public double DefaultSizeOf(DiagramTextRole role) => role switch
    {
        DiagramTextRole.ShapeLabel => DefaultSize,
        DiagramTextRole.TextNode => TextNodeSize,
        DiagramTextRole.WireLabel or DiagramTextRole.SectionTitle => ChipSize,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown text role."),
    };

    public string FamilyOf(DiagramTextStyle style) => style.FontFamily ?? DefaultFamily;

    /// <summary>Family of the node's label; section titles always use the default.</summary>
    public string FamilyOf(DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.IsSection ? DefaultFamily : FamilyOf(node.TextStyle);
    }

    /// <summary>The style's own size, or the role's default size when it has none.</summary>
    public double SizeOf(DiagramTextRole role, DiagramTextStyle style) => style.FontSize ?? DefaultSizeOf(role);

    /// <summary>Font size of the node's label; section titles always use the default chip size.</summary>
    public double SizeOf(DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.IsSection ? SectionChip.FontSize : SizeOf(RoleOf(node), node.TextStyle);
    }

    /// <summary>Wire label chip in world units for the wire's text style.</summary>
    public DiagramTextChip WireChip(DiagramTextStyle style) => style.FontSize is { } size ? WireChipOf(size) : defaultWireChip;

    private static DiagramTextChip WireChipOf(double fontSize) =>
        new(fontSize, ChipScaled(fontSize, DesignWireChipHeight), ChipScaled(fontSize, DesignWireChipPaddingX));

    // Multiplying before dividing keeps the design sizes exact at the design font sizes.
    private static double ChipScaled(double chipFontSize, double designValue) => chipFontSize * designValue / DesignChipFontSize;

    private double Scaled(double designSize) => DefaultSize * designSize / DefaultFontSize;
}
