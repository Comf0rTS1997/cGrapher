using System.Globalization;
using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    /// <summary>Longest side of a node created by dropping an image on empty canvas.</summary>
    public const double ImageNodeMaxSize = 200;

    /// <summary>Images should be downscaled to at most this many pixels on the longest side before <see cref="AddImage"/>.</summary>
    public const int ImageMaxPixels = 512;

    private DrawSession? draw;

    /// <summary>Adds a default-size node centred on the point (snapped), selects it and commits.</summary>
    public DiagramNode AddNode(DiagramNodeKind kind, GeoPoint center)
    {
        var info = DiagramNodeKinds.Get(kind);
        var bounds = new GeoRect(Snap(center.X - (info.DefaultWidth / 2)), Snap(center.Y - (info.DefaultHeight / 2)), info.DefaultWidth, info.DefaultHeight);
        return AddAndSelect(CreateNode(kind, bounds, DefaultColorFor(kind)));
    }

    /// <summary>Starts drawing a node with a shape or section tool; the start point is snapped.</summary>
    public void BeginDraw(DiagramNodeKind kind, GeoPoint pointer)
    {
        EnsureNoGesture();
        _ = DiagramNodeKinds.Get(kind);
        CompletePendingEdit();
        draw = new DrawSession(kind, new GeoPoint(Snap(pointer.X), Snap(pointer.Y)));
    }

    /// <summary>Preview rectangle for the drawn node; keepSquare is Shift, bypassSnapping is Alt.</summary>
    public GeoRect UpdateDraw(GeoPoint pointer, bool keepSquare, bool bypassSnapping)
    {
        var session = draw ?? throw NoGesture("draw");
        var corner = bypassSnapping ? pointer : new GeoPoint(Snap(pointer.X), Snap(pointer.Y));
        var (width, height) = (corner.X - session.Start.X, corner.Y - session.Start.Y);
        if (keepSquare)
        {
            var side = Math.Max(Math.Abs(width), Math.Abs(height));
            (width, height) = (SignOrPositive(width) * side, SignOrPositive(height) * side);
        }

        session.Rect = GeoRect.FromCorners(session.Start, session.Start + new GeoPoint(width, height));
        return session.Rect.Value;
    }

    /// <summary>Creates the drawn node; a click or tiny drag places a default-size node centred on the start.</summary>
    public DiagramNode EndDraw(double zoom)
    {
        var session = draw ?? throw NoGesture("draw");
        draw = null;
        var info = DiagramNodeKinds.Get(session.Kind);
        var clickSize = HitTestTolerances.ToWorld(HitTestTolerances.DrawClickSize, zoom);
        var rect = session.Rect is { } drawn && (drawn.Width >= clickSize || drawn.Height >= clickSize)
            ? drawn
            : new GeoRect(Snap(session.Start.X - (info.DefaultWidth / 2)), Snap(session.Start.Y - (info.DefaultHeight / 2)), info.DefaultWidth, info.DefaultHeight);
        var min = MinSizeOf(session.Kind);
        var bounds = new GeoRect(rect.X, rect.Y, Math.Max(rect.Width, min), Math.Max(rect.Height, min));
        return AddAndSelect(CreateNode(session.Kind, bounds, DefaultColorFor(session.Kind)));
    }

    public void CancelDraw()
    {
        _ = draw ?? throw NoGesture("draw");
        draw = null;
    }

    /// <summary>Image dropped on empty canvas: a gray rounded node filled with the image, sized from its pixels.</summary>
    public DiagramNode AddImageNode(GeoPoint center, string imageId, int pixelWidth, int pixelHeight, string label)
    {
        RequireImage(imageId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        ArgumentNullException.ThrowIfNull(label);
        var scale = ImageNodeMaxSize / Math.Max(pixelWidth, pixelHeight);
        var width = Math.Max(ShapeMetrics.MinNodeSize, GeoMath.RoundHalfUp(pixelWidth * scale));
        var height = Math.Max(ShapeMetrics.MinNodeSize, GeoMath.RoundHalfUp(pixelHeight * scale));
        var bounds = new GeoRect(Snap(center.X - (width / 2)), Snap(center.Y - (height / 2)), width, height);
        var node = CreateNode(DiagramNodeKind.RoundedRectangle, bounds, DiagramColor.Gray).WithLabel(label).WithImage(imageId, DiagramImageMode.Fill);
        return AddAndSelect(node);
    }

    /// <summary>Deletes the selection; sections take their contents along and attached wires go too.</summary>
    public void DeleteSelection()
    {
        SettleLiveEdits();
        if (selection.Count == 0)
        {
            return;
        }

        Sections.RemoveNodes(selection.ToArray());
        PruneSelection();
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
    }

    /// <summary>Sets a node, section or wire label as typed and records it, together with a pending <see cref="UpdateLabel"/> pass on the same object.</summary>
    public void SetLabel(string objectId, string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        RequireObject(objectId);
        CompletePendingEditExcept(PendingEditKind.Label, objectId);
        ReplaceLabel(objectId, label);
        CommitAndNotify(DiagramEditorChanges.Content);
    }

    /// <summary>Sets a label live as typed; <see cref="CompletePendingEdit"/> records the whole editing pass as one undo step.</summary>
    public void UpdateLabel(string objectId, string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        RequireObject(objectId);
        if (LabelOf(objectId) == label)
        {
            return;
        }

        ContinuePendingEdit(PendingEditKind.Label, [objectId]);
        ReplaceLabel(objectId, label);
        Notify(DiagramEditorChanges.Content | DiagramEditorChanges.Commands);
    }

    /// <summary>Finishes in-place editing: trims the text and deletes a text node left empty; a pending <see cref="UpdateLabel"/> pass joins this step.</summary>
    public void CommitLabelEdit(string objectId, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        RequireObject(objectId);
        CompletePendingEditExcept(PendingEditKind.Label, objectId);
        var trimmed = text.Trim();
        ReplaceLabel(objectId, trimmed);
        if (trimmed.Length == 0 && Document.FindNode(objectId) is { Kind: DiagramNodeKind.Text })
        {
            Sections.RemoveNodes([objectId]);
            PruneSelection();
        }

        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
    }

    /// <summary>Changes the kind of a shape; sections cannot change kind and shapes cannot become sections.</summary>
    public void SetNodeKind(string nodeId, DiagramNodeKind kind)
    {
        SettleLiveEdits();
        var node = Document.GetNode(nodeId);
        _ = DiagramNodeKinds.Get(kind);
        if (node.IsSection || kind == DiagramNodeKind.Section)
        {
            throw new InvalidOperationException("Only shapes can change kind, and only to another shape kind.");
        }

        Document.ReplaceNode(node with
        {
            Kind = kind,
        });
        CommitAndNotify(DiagramEditorChanges.Content);
    }

    /// <summary>Applies numeric layout fields: position moves contents along, size respects minimums, membership updates.</summary>
    public void SetNodeGeometry(string nodeId, GeoRect bounds)
    {
        if (!double.IsFinite(bounds.X) || !double.IsFinite(bounds.Y) || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
        {
            throw new ArgumentOutOfRangeException(nameof(bounds), bounds, "Geometry values must be finite.");
        }

        SettleLiveEdits();
        var node = Document.GetNode(nodeId);
        TranslateWithDescendants(nodeId, bounds.X - node.X, bounds.Y - node.Y);
        node = Document.GetNode(nodeId);
        var min = MinSizeOf(node.Kind);
        Document.ReplaceNode(node.WithBounds(new GeoRect(node.X, node.Y, Math.Max(min, bounds.Width), Math.Max(min, bounds.Height))));
        ReparentAfterGeometryChange(nodeId);
        CommitAndNotify(DiagramEditorChanges.Content);
    }

    private DiagramNode CreateNode(DiagramNodeKind kind, GeoRect bounds, DiagramColor color) => new()
    {
        Id = Document.NextNodeId(),
        Kind = kind,
        X = bounds.X,
        Y = bounds.Y,
        Width = bounds.Width,
        Height = bounds.Height,
        Label = kind == DiagramNodeKind.Section ? NextSectionName() : string.Empty,
        Color = color,
        TextStyle = kind == DiagramNodeKind.Text ? DiagramTextStyle.BoldOnly : DiagramTextStyle.Plain,
    };

    /// <summary>Adds the node with automatic section membership, selects it alone and commits.</summary>
    private DiagramNode AddAndSelect(DiagramNode node)
    {
        SettleLiveEdits();
        Document.AddNode(node);
        ReparentAfterGeometryChange(node.Id);
        selection.Clear();
        selection.Add(node.Id);
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
        return Document.GetNode(node.Id);
    }

    private DiagramColor DefaultColorFor(DiagramNodeKind kind) =>
        kind is DiagramNodeKind.Text or DiagramNodeKind.Section ? DiagramColor.Gray : LastNodeColor;

    private string NextSectionName()
    {
        var count = Document.Nodes.Count(node => node.IsSection);
        return string.Create(CultureInfo.InvariantCulture, $"{SectionMetrics.NamePrefix} {count + 1}");
    }

    private void ReplaceLabel(string objectId, string label)
    {
        if (Document.FindNode(objectId) is { } node)
        {
            Document.ReplaceNode(node.WithLabel(label));
            return;
        }

        Document.ReplaceWire(Document.GetWire(objectId).WithLabel(label));
    }

    private string LabelOf(string objectId) => Document.FindNode(objectId)?.Label ?? Document.GetWire(objectId).Label;

    private void RequireImage(string imageId)
    {
        ArgumentNullException.ThrowIfNull(imageId);
        if (!Document.Images.ContainsKey(imageId))
        {
            throw new ArgumentException($"No image with id '{imageId}' exists.", nameof(imageId));
        }
    }

    private static double SignOrPositive(double value) => value < 0 ? -1 : 1;

    private sealed class DrawSession(DiagramNodeKind kind, GeoPoint start)
    {
        public DiagramNodeKind Kind { get; } = kind;

        public GeoPoint Start { get; } = start;

        public GeoRect? Rect { get; set; }
    }
}
