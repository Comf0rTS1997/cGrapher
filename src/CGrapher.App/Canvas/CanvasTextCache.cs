using CGrapher.App.Common;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;

namespace CGrapher.App.Canvas;

/// <summary>Text layouts for node labels, wire label chips and section titles; also measures chips for hit testing.</summary>
internal sealed class CanvasTextCache : ICanvasLabelMeasurer
{
    // Chips never wrap, so they are laid out on a line wider than any label.
    private const float UnboundedWidth = 100_000;
    private const float NoHeight = 0;

    // Distinct label texts a session measures stay far below this; past it the widths are simply measured again.
    private const int MaxMeasuredWidths = 65_536;

    private readonly CanvasKeyedCache<string, NodeLabelKey, CanvasTextLayout> nodeLabels = new();
    private readonly CanvasKeyedCache<string, ChipKey, CanvasTextChip> wireLabels = new();
    private readonly CanvasKeyedCache<string, ChipKey, CanvasTextChip> sectionTitles = new();

    // Chip widths depend only on the text and its font, so they outlive devices and documents and equal labels are measured once.
    private readonly Dictionary<ChipKey, float> wireLabelWidths = [];
    private readonly AppTextFont textFont;
    private CanvasDevice device;

    /// <summary>Families resolve through the app font, so the design family maps to the installed one and Win2D never falls back on its own.</summary>
    public CanvasTextCache(CanvasDevice device, AppTextFont textFont)
    {
        this.device = device;
        this.textFont = textFont;
    }

    /// <summary>Number of cached layouts.</summary>
    public int Count => nodeLabels.Count + wireLabels.Count + sectionTitles.Count;

    /// <summary>Centred, wrapping label laid out in the node's label box (node-local coordinates).</summary>
    public CanvasTextLayout NodeLabel(DiagramNode node, GeoRect box, DiagramTextMetrics metrics)
    {
        var key = new NodeLabelKey(node.Label, box.Width, box.Height, CanvasTextFont.OfNode(node, metrics), CanvasTextStyles.IsCaption(node));
        return nodeLabels.GetOrCreate(node.Id, key, (device, textFont), CreateNodeLabel);
    }

    public CanvasTextChip WireLabel(DiagramWire wire, DiagramTextMetrics metrics) =>
        wireLabels.GetOrCreate(wire.Id, new ChipKey(wire.Label, CanvasTextFont.OfWire(wire, metrics)), (device, textFont), CreateWireChip);

    public CanvasTextChip SectionTitle(DiagramNode section, DiagramTextMetrics metrics) =>
        sectionTitles.GetOrCreate(section.Id, new ChipKey(CanvasTextStyles.TitleOf(section), CanvasTextFont.OfSectionTitle(metrics)), (device, textFont), CreateSectionChip);

    public double SectionTitleWidth(DiagramNode section, DiagramTextMetrics metrics) =>
        SectionTitle(section, metrics).TextWidth + (2 * metrics.SectionChip.PaddingX);

    /// <summary>Chip width with padding; measuring lays the text out once per distinct text and font and keeps no layout, so opening a file stays cheap.</summary>
    public double WireLabelWidth(DiagramWire wire, DiagramTextMetrics metrics)
    {
        var key = new ChipKey(wire.Label, CanvasTextFont.OfWire(wire, metrics));
        if (!wireLabelWidths.TryGetValue(key, out var textWidth))
        {
            if (wireLabelWidths.Count >= MaxMeasuredWidths)
            {
                wireLabelWidths.Clear();
            }

            using var chip = CreateWireChip(key, (device, textFont));
            textWidth = chip.TextWidth;
            wireLabelWidths.Add(key, textWidth);
        }

        return textWidth + (2 * metrics.WireChip(wire.TextStyle).PaddingX);
    }

    public void Reset(CanvasDevice newDevice)
    {
        Clear();
        device = newDevice;
    }

    /// <summary>Drops layouts of objects that left the document.</summary>
    public void Prune(DiagramDocument document)
    {
        nodeLabels.RemoveWhere(id => document.FindNode(id) is null);
        sectionTitles.RemoveWhere(id => document.FindNode(id) is null);
        wireLabels.RemoveWhere(id => document.FindWire(id) is null);
    }

    /// <summary>Keeps each kind of layout to the most recently drawn or measured entries.</summary>
    public void Trim(int capacity)
    {
        nodeLabels.Trim(capacity);
        wireLabels.Trim(capacity);
        sectionTitles.Trim(capacity);
    }

    public void Clear()
    {
        nodeLabels.Clear();
        wireLabels.Clear();
        sectionTitles.Clear();
    }

    /// <summary>Drops every layout and measured width after the default font changed, since none in the old font is drawn again soon.</summary>
    public void ForgetFonts()
    {
        Clear();
        wireLabelWidths.Clear();
    }

    private static CanvasTextLayout CreateNodeLabel(NodeLabelKey key, (CanvasDevice Device, AppTextFont TextFont) state)
    {
        using var format = CreateFormat(key.Font, state.TextFont);
        format.HorizontalAlignment = CanvasHorizontalAlignment.Center;
        format.VerticalAlignment = key.IsCaption ? CanvasVerticalAlignment.Top : CanvasVerticalAlignment.Center;
        format.WordWrapping = CanvasWordWrapping.EmergencyBreak;
        var layout = new CanvasTextLayout(state.Device, key.Label, format, (float)key.Width, (float)key.Height);
        Underline(layout, key.Label, key.Font.Underline);

        // Clipping pushes a clip per label and splits Direct2D's text batch, so only text whose ink leaves its box is clipped.
        var ink = layout.DrawBounds;
        var fits = ink.Left >= 0 && ink.Top >= 0 && ink.Right <= key.Width && ink.Bottom <= key.Height;
        layout.Options = fits ? CanvasDrawTextOptions.Default : CanvasDrawTextOptions.Clip;
        return layout;
    }

    private static CanvasTextChip CreateWireChip(ChipKey key, (CanvasDevice Device, AppTextFont TextFont) state)
    {
        using var format = CreateFormat(key.Font, state.TextFont);
        format.WordWrapping = CanvasWordWrapping.NoWrap;
        var layout = new CanvasTextLayout(state.Device, key.Text, format, UnboundedWidth, NoHeight);
        Underline(layout, key.Text, key.Font.Underline);
        return new CanvasTextChip(layout);
    }

    private static CanvasTextChip CreateSectionChip(ChipKey key, (CanvasDevice Device, AppTextFont TextFont) state)
    {
        using var format = CreateFormat(key.Font, state.TextFont);
        format.WordWrapping = CanvasWordWrapping.NoWrap;
        format.TrimmingGranularity = CanvasTextTrimmingGranularity.Character;
        format.TrimmingSign = CanvasTrimmingSign.Ellipsis;
        return new CanvasTextChip(new CanvasTextLayout(state.Device, key.Text, format, UnboundedWidth, NoHeight));
    }

    private static CanvasTextFormat CreateFormat(CanvasTextFont font, AppTextFont textFont) =>
        CanvasTextStyles.CreateFormat(textFont.Resolve(font.Family), font.Size, font.Bold, font.Italic);

    private static void Underline(CanvasTextLayout layout, string text, bool underline)
    {
        if (underline && text.Length > 0)
        {
            layout.SetUnderline(0, text.Length, true);
        }
    }

    private readonly record struct ChipKey(string Text, CanvasTextFont Font);

    private readonly record struct NodeLabelKey(string Label, double Width, double Height, CanvasTextFont Font, bool IsCaption);
}
