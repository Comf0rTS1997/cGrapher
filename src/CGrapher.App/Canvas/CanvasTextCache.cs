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
    private readonly CanvasKeyedCache<string, string, CanvasTextChip> sectionTitles = new();

    // Chip widths depend only on the text, its style and this cache's font, so they outlive devices and documents and equal labels are measured once.
    private readonly Dictionary<ChipKey, float> wireLabelWidths = [];
    private readonly string fontFamily;
    private CanvasDevice device;

    /// <summary>The font family is the installed one diagram text resolves to, so Win2D never falls back on its own.</summary>
    public CanvasTextCache(CanvasDevice device, string fontFamily)
    {
        this.device = device;
        this.fontFamily = fontFamily;
    }

    /// <summary>Number of cached layouts.</summary>
    public int Count => nodeLabels.Count + wireLabels.Count + sectionTitles.Count;

    /// <summary>Centred, wrapping label laid out in the node's label box (node-local coordinates).</summary>
    public CanvasTextLayout NodeLabel(DiagramNode node, GeoRect box)
    {
        var key = new NodeLabelKey(
            node.Label,
            box.Width,
            box.Height,
            CanvasTextStyles.FontSizeOf(node),
            StyleKey.Of(node.TextStyle),
            CanvasTextStyles.IsCaption(node));
        return nodeLabels.GetOrCreate(node.Id, key, (device, fontFamily), CreateNodeLabel);
    }

    public CanvasTextChip WireLabel(DiagramWire wire)
    {
        return wireLabels.GetOrCreate(wire.Id, new ChipKey(wire.Label, StyleKey.Of(wire.TextStyle)), (device, fontFamily), CreateWireChip);
    }

    public CanvasTextChip SectionTitle(DiagramNode section) =>
        sectionTitles.GetOrCreate(section.Id, CanvasTextStyles.TitleOf(section), (device, fontFamily), CreateSectionChip);

    public double SectionTitleWidth(DiagramNode section) =>
        SectionTitle(section).TextWidth + (2 * CanvasTextStyles.SectionChipPaddingX);

    /// <summary>Chip width with padding; measuring lays the text out once per distinct text and style and keeps no layout, so opening a file stays cheap.</summary>
    public double WireLabelWidth(DiagramWire wire)
    {
        var key = new ChipKey(wire.Label, StyleKey.Of(wire.TextStyle));
        if (!wireLabelWidths.TryGetValue(key, out var textWidth))
        {
            if (wireLabelWidths.Count >= MaxMeasuredWidths)
            {
                wireLabelWidths.Clear();
            }

            using var chip = CreateWireChip(key, (device, fontFamily));
            textWidth = chip.TextWidth;
            wireLabelWidths.Add(key, textWidth);
        }

        return textWidth + (2 * CanvasTextStyles.WireChipPaddingX);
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

    private static CanvasTextLayout CreateNodeLabel(NodeLabelKey key, (CanvasDevice Device, string Family) state)
    {
        using var format = CanvasTextStyles.CreateFormat(state.Family, key.FontSize, key.Style.Bold, key.Style.Italic);
        format.HorizontalAlignment = CanvasHorizontalAlignment.Center;
        format.VerticalAlignment = key.IsCaption ? CanvasVerticalAlignment.Top : CanvasVerticalAlignment.Center;
        format.WordWrapping = CanvasWordWrapping.EmergencyBreak;
        var layout = new CanvasTextLayout(state.Device, key.Label, format, (float)key.Width, (float)key.Height);
        Underline(layout, key.Label, key.Style.Underline);

        // Clipping pushes a clip per label and splits Direct2D's text batch, so only text whose ink leaves its box is clipped.
        var ink = layout.DrawBounds;
        var fits = ink.Left >= 0 && ink.Top >= 0 && ink.Right <= key.Width && ink.Bottom <= key.Height;
        layout.Options = fits ? CanvasDrawTextOptions.Default : CanvasDrawTextOptions.Clip;
        return layout;
    }

    private static CanvasTextChip CreateWireChip(ChipKey key, (CanvasDevice Device, string Family) state)
    {
        using var format = CanvasTextStyles.CreateFormat(state.Family, CanvasTextStyles.ChipFontSize, key.Style.Bold, key.Style.Italic);
        format.WordWrapping = CanvasWordWrapping.NoWrap;
        var layout = new CanvasTextLayout(state.Device, key.Text, format, UnboundedWidth, NoHeight);
        Underline(layout, key.Text, key.Style.Underline);
        return new CanvasTextChip(layout);
    }

    private static CanvasTextChip CreateSectionChip(string title, (CanvasDevice Device, string Family) state)
    {
        using var format = CanvasTextStyles.CreateFormat(state.Family, CanvasTextStyles.ChipFontSize, true, false);
        format.WordWrapping = CanvasWordWrapping.NoWrap;
        format.TrimmingGranularity = CanvasTextTrimmingGranularity.Character;
        format.TrimmingSign = CanvasTrimmingSign.Ellipsis;
        return new CanvasTextChip(new CanvasTextLayout(state.Device, title, format, UnboundedWidth, NoHeight));
    }

    private static void Underline(CanvasTextLayout layout, string text, bool underline)
    {
        if (underline && text.Length > 0)
        {
            layout.SetUnderline(0, text.Length, true);
        }
    }

    private readonly record struct StyleKey(bool Bold, bool Italic, bool Underline)
    {
        public static StyleKey Of(DiagramTextStyle style) => new(style.Bold, style.Italic, style.Underline);
    }

    private readonly record struct ChipKey(string Text, StyleKey Style);

    private readonly record struct NodeLabelKey(string Label, double Width, double Height, float FontSize, StyleKey Style, bool IsCaption);
}
