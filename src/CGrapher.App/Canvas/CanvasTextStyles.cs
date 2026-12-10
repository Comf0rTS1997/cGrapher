using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.UI.Text;
using Windows.UI.Text;

namespace CGrapher.App.Canvas;

/// <summary>Label text helpers and chip corners from the design, shared by the renderer, the measurer and the label editor; fonts and chip sizes come from DiagramTextMetrics.</summary>
internal static class CanvasTextStyles
{
    public const float ChipCornerRadius = 4;

    /// <summary>Text drawn on a section title chip when the section has no name.</summary>
    public const string UntitledSection = "Section";

    /// <summary>True when the label is a caption under a fill-mode image rather than text inside the shape.</summary>
    public static bool IsCaption(DiagramNode node) => node.ImageId is not null && node.ImageMode == DiagramImageMode.Fill;

    public static string TitleOf(DiagramNode section) => section.Label.Length > 0 ? section.Label : UntitledSection;

    public static FontWeight Weight(bool bold) => bold ? FontWeights.SemiBold : FontWeights.Normal;

    public static FontStyle Style(bool italic) => italic ? FontStyle.Italic : FontStyle.Normal;

    /// <summary>Text format in an installed font family; the caller owns and disposes it.</summary>
    public static CanvasTextFormat CreateFormat(string fontFamily, float fontSize, bool bold, bool italic) => new()
    {
        FontFamily = fontFamily,
        FontSize = fontSize,
        FontWeight = Weight(bold),
        FontStyle = Style(italic),
    };
}
