using CGrapher.Core.Model;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    /// <summary>Sets the fill (nodes) or line (wires) colour of the selection; shapes also update the next-shape colour.</summary>
    public void SetColor(DiagramColor color)
    {
        SettleLiveEdits();
        var nodes = SelectedNodes;
        var wires = SelectedWires;
        if (nodes.Count == 0 && wires.Count == 0)
        {
            return;
        }

        foreach (var node in nodes)
        {
            Document.ReplaceNode(node.WithColor(color));
        }

        foreach (var wire in wires)
        {
            Document.ReplaceWire(wire.WithColor(color));
        }

        if (nodes.Count > 0)
        {
            LastNodeColor = color;
        }

        CommitAndNotify(DiagramEditorChanges.Content);
    }

    /// <summary>Sets the text colour of selected shapes and wires; null means automatic.</summary>
    public void SetTextColor(DiagramColor? color) =>
        UpdateTextStyles(style => new DiagramTextStyle(style.Bold, style.Italic, style.Underline, color));

    /// <summary>Turns the format on for every text target unless all already have it, in which case it turns off.</summary>
    public void ToggleTextFormat(DiagramEditorTextFormat format)
    {
        var allOn = SelectedTextNodes.Select(node => node.TextStyle).Concat(SelectedWires.Select(wire => wire.TextStyle)).All(style => HasFormat(style, format));
        UpdateTextStyles(style => WithFormat(style, format, !allOn));
    }

    /// <summary>Remembers a custom colour (deduplicated, newest 16 kept) unless it equals a palette stroke in the theme.</summary>
    public DiagramColor AddCustomColor(PaletteRgb rgb, PaletteTheme theme)
    {
        var color = DiagramColor.FromRgb(rgb);
        var isPaletteStroke = PaletteResolver.Keys.Any(key => PaletteResolver.Swatch(key, theme).Stroke == rgb);
        if (!isPaletteStroke && Document.AddCustomColor(color))
        {
            Notify(DiagramEditorChanges.Content);
        }

        return color;
    }

    /// <summary>Stores a PNG or JPEG within <see cref="DiagramImageFormat"/> limits in the append-only image store and returns the new image id.</summary>
    public string AddImage(ReadOnlySpan<byte> data, string mimeType)
    {
        ArgumentNullException.ThrowIfNull(mimeType);
        if (DiagramImageFormat.FindProblem(data, mimeType) is { } problem)
        {
            throw new ArgumentException($"The image cannot be stored: {problem}.", nameof(data));
        }

        var image = new DiagramImage(Document.NextImageId(), mimeType, data);
        Document.AddImage(image);
        return image.Id;
    }

    /// <summary>Shows the image on every selected shape, keeping each shape's image mode.</summary>
    public void SetImage(string imageId)
    {
        RequireImage(imageId);
        SettleLiveEdits();
        var targets = SelectedNodes.Where(node => !node.IsSection).ToArray();
        if (targets.Length == 0)
        {
            return;
        }

        foreach (var node in targets)
        {
            Document.ReplaceNode(node.WithImage(imageId, node.ImageMode));
        }

        CommitAndNotify(DiagramEditorChanges.Content);
    }

    /// <summary>Image dropped onto a shape.</summary>
    public void SetNodeImage(string nodeId, string imageId)
    {
        RequireImage(imageId);
        SettleLiveEdits();
        var node = Document.GetNode(nodeId);
        if (node.IsSection)
        {
            throw new InvalidOperationException("Sections cannot show an image.");
        }

        Document.ReplaceNode(node.WithImage(imageId, node.ImageMode));
        CommitAndNotify(DiagramEditorChanges.Content);
    }

    public void RemoveImage() => UpdateImageNodes(node => node.WithImage(null, node.ImageMode));

    public void SetImageMode(DiagramImageMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown image mode.");
        }

        UpdateImageNodes(node => node.WithImage(node.ImageId, mode));
    }

    private void UpdateImageNodes(Func<DiagramNode, DiagramNode> change)
    {
        SettleLiveEdits();
        var targets = SelectedNodes.Where(node => node.ImageId is not null).ToArray();
        if (targets.Length == 0)
        {
            return;
        }

        foreach (var node in targets)
        {
            Document.ReplaceNode(change(node));
        }

        CommitAndNotify(DiagramEditorChanges.Content);
    }

    private void UpdateTextStyles(Func<DiagramTextStyle, DiagramTextStyle> change)
    {
        SettleLiveEdits();
        var nodes = SelectedTextNodes;
        var wires = SelectedWires;
        if (nodes.Count == 0 && wires.Count == 0)
        {
            return;
        }

        foreach (var node in nodes)
        {
            Document.ReplaceNode(node.WithTextStyle(change(node.TextStyle)));
        }

        foreach (var wire in wires)
        {
            Document.ReplaceWire(wire.WithTextStyle(change(wire.TextStyle)));
        }

        CommitAndNotify(DiagramEditorChanges.Content);
    }

    private static bool HasFormat(DiagramTextStyle style, DiagramEditorTextFormat format) => format switch
    {
        DiagramEditorTextFormat.Bold => style.Bold,
        DiagramEditorTextFormat.Italic => style.Italic,
        DiagramEditorTextFormat.Underline => style.Underline,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown text format."),
    };

    private static DiagramTextStyle WithFormat(DiagramTextStyle style, DiagramEditorTextFormat format, bool on) => format switch
    {
        DiagramEditorTextFormat.Bold => new DiagramTextStyle(on, style.Italic, style.Underline, style.TextColor),
        DiagramEditorTextFormat.Italic => new DiagramTextStyle(style.Bold, on, style.Underline, style.TextColor),
        DiagramEditorTextFormat.Underline => new DiagramTextStyle(style.Bold, style.Italic, on, style.TextColor),
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown text format."),
    };
}
