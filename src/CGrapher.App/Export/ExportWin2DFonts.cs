using CGrapher.App.Common;
using CGrapher.Core.Export;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Windows.UI.Text;

namespace CGrapher.App.Export;

/// <summary>Win2D text formats and single-line layouts for export fonts, each drawn in the installed family the canvas resolves it to.</summary>
public sealed class ExportWin2DFonts
{
    /// <summary>Layout width for text that never wraps, wider than any label (the canvas chips use the same).</summary>
    public const float UnboundedWidth = 100_000;

    private const float NoHeight = 0;
    private const int MinWeight = 1;
    private const int MaxWeight = 999;

    private readonly AppTextFont textFont;

    public ExportWin2DFonts(AppTextFont textFont)
    {
        this.textFont = textFont;
    }

    /// <summary>Text format in the font; the caller disposes it.</summary>
    public CanvasTextFormat CreateFormat(ExportFont font, CanvasWordWrapping wrapping)
    {
        ArgumentNullException.ThrowIfNull(font);
        return new CanvasTextFormat
        {
            FontFamily = textFont.Resolve(font.Family),
            FontSize = (float)font.Size,
            FontWeight = new FontWeight((ushort)Math.Clamp(font.Weight, MinWeight, MaxWeight)),
            FontStyle = font.Italic ? FontStyle.Italic : FontStyle.Normal,
            WordWrapping = wrapping,
        };
    }

    /// <summary>Unwrapped layout of one line from its top-left, underlined when the font is; the caller disposes it.</summary>
    public CanvasTextLayout CreateLineLayout(ICanvasResourceCreator creator, string text, ExportFont font)
    {
        using var format = CreateFormat(font, CanvasWordWrapping.NoWrap);
        var layout = new CanvasTextLayout(creator, text, format, UnboundedWidth, NoHeight);
        Underline(layout, text, font.Underline);
        return layout;
    }

    public static void Underline(CanvasTextLayout layout, string text, bool underline)
    {
        if (underline && text.Length > 0)
        {
            layout.SetUnderline(0, text.Length, true);
        }
    }
}
