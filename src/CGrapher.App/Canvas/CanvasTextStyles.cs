using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.UI.Text;
using Windows.UI.Text;

namespace CGrapher.App.Canvas;

/// <summary>Label fonts and chip metrics from the design, shared by the renderer, the measurer and the label editor.</summary>
internal static class CanvasTextStyles
{
    public const float ShapeFontSize = 14;

    public const float TextNodeFontSize = 16;

    /// <summary>Font size of wire label and section title chips.</summary>
    public const float ChipFontSize = 12;

    public const float WireChipPaddingX = 6;

    /// <summary>Height of a wire label chip in world units (12 px text on an 18 px line).</summary>
    public const float WireChipHeight = 18;

    public const float SectionChipPaddingX = 8;

    /// <summary>Height of a section title chip in screen DIPs (12 px text on a 22 px line).</summary>
    public const float SectionChipHeight = 22;

    public const float ChipCornerRadius = 4;

    /// <summary>Text drawn on a section title chip when the section has no name.</summary>
    public const string UntitledSection = "Section";

    public static float FontSizeOf(DiagramNode node) => node.Kind == DiagramNodeKind.Text ? TextNodeFontSize : ShapeFontSize;

    /// <summary>True when the label is a caption under a fill-mode image rather than text inside the shape.</summary>
    public static bool IsCaption(DiagramNode node) => node.ImageId is not null && node.ImageMode == DiagramImageMode.Fill;

    public static string TitleOf(DiagramNode section) => section.Label.Length > 0 ? section.Label : UntitledSection;

    public static FontWeight Weight(bool bold) => bold ? FontWeights.SemiBold : FontWeights.Normal;

    public static FontStyle Style(bool italic) => italic ? FontStyle.Italic : FontStyle.Normal;

    /// <summary>Text format in the installed label font family; the caller owns and disposes it.</summary>
    public static CanvasTextFormat CreateFormat(string fontFamily, float fontSize, bool bold, bool italic) => new()
    {
        FontFamily = fontFamily,
        FontSize = fontSize,
        FontWeight = Weight(bold),
        FontStyle = Style(italic),
    };
}
