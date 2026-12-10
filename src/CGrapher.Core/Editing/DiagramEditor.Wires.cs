using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Snapping;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    /// <summary>Adds a wire with the default routing, selects it and commits.</summary>
    public DiagramWire AddWire(DiagramWireEnd from, DiagramWireEnd to)
    {
        SettleLiveEdits();
        var wire = CreateWire(from, to);
        Document.AddWire(wire);
        selection.Clear();
        selection.Add(wire.Id);
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
        return wire;
    }

    /// <summary>Snaps a dragged wire end to the node and port near the pointer, else to the grid unless bypassed, and builds the preview path.</summary>
    public DiagramEditorLinkPreview PreviewLink(DiagramWireEnd fixedEnd, GeoPoint pointer, double zoom, DiagramRouting routing, bool bypassSnapping)
    {
        ValidateEnd(fixedEnd);
        var snapDistance = HitTestTolerances.ToWorld(HitTestTolerances.PortSnap, zoom);
        var target = HitTester.NodeAt(pointer, snapDistance, fixedEnd.AttachedNodeId);
        var side = target is null ? null : ShapePorts.NearestPort(target, pointer, snapDistance);
        DiagramWireEnd proposed = target is null ? LooseEndAt(pointer, bypassSnapping) : new DiagramWireEnd.Attached(target.Id, side);
        var terminals = WireRouter.ResolveTerminals(Document, fixedEnd, proposed);
        var geometry = WireRouter.Build(routing, DiagramWire.DefaultWidth, false, false, terminals);
        return new DiagramEditorLinkPreview(target?.Id, side, proposed, geometry);
    }

    /// <summary>Loose wire end at the point, snapped to the grid like moves unless Alt bypasses it.</summary>
    public DiagramWireEnd.Loose LooseEndAt(GeoPoint point, bool bypassSnapping) =>
        new(bypassSnapping ? point : SnapGrid.Snap(point, settings.SnapToGrid));

    /// <summary>"No shape" in the picker: the dragged wire keeps a loose end at the drop point.</summary>
    public DiagramWire AddWireWithLooseEnd(DiagramWireEnd.Attached from, GeoPoint point) => AddWire(from, new DiagramWireEnd.Loose(point));

    /// <summary>Picker choice for a wire dropped on empty canvas: a new node whose facing port sits on the drop point.</summary>
    public DiagramNode AddWireWithNewNode(DiagramWireEnd.Attached from, GeoPoint drop, DiagramNodeKind kind)
    {
        ValidateEnd(from);
        if (kind == DiagramNodeKind.Section)
        {
            throw new ArgumentException("A wire cannot end in a section.", nameof(kind));
        }

        SettleLiveEdits();
        var source = Document.GetNode(from.NodeId);
        var startSide = from.Side ?? ShapePorts.FacingSide(source.Bounds, drop);
        var entrySide = ShapePorts.FreeSide(ShapePorts.Position(source, startSide), drop);
        var info = DiagramNodeKinds.Get(kind);
        var anchor = ShapePorts.Position(kind, new GeoRect(0, 0, info.DefaultWidth, info.DefaultHeight), entrySide);
        var bounds = new GeoRect(Snap(drop.X - anchor.X), Snap(drop.Y - anchor.Y), info.DefaultWidth, info.DefaultHeight);
        var node = CreateNode(kind, bounds, NewEndColor(kind, source));
        Document.AddNode(node);
        Sections.AutoParent(node.Id);
        Document.AddWire(CreateWire(from, new DiagramWireEnd.Attached(node.Id, null)));
        selection.Clear();
        selection.Add(node.Id);
        CommitAndNotify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection);
        return Document.GetNode(node.Id);
    }

    /// <summary>Moves one end of a wire to a node port or a loose point.</summary>
    public void ReconnectWireEnd(string wireId, DiagramWireEndRole role, DiagramWireEnd end)
    {
        ValidateEnd(end);
        SettleLiveEdits();
        var wire = Document.GetWire(wireId);
        Document.ReplaceWire(wire.WithEnd(role, end));
        CommitAndNotify(DiagramEditorChanges.Content);
    }

    public void SetWireRouting(DiagramRouting routing)
    {
        if (!Enum.IsDefined(routing))
        {
            throw new ArgumentOutOfRangeException(nameof(routing), routing, "Unknown wire routing.");
        }

        UpdateSelectedWires(wire => wire with
        {
            Routing = routing,
        });
    }

    public void SetWireDashed(bool dashed) => UpdateSelectedWires(wire => wire with
    {
        Dashed = dashed,
    });

    /// <summary>Sets the stroke width, rounded to the 0.5 step and clamped to 1–6.</summary>
    public void SetWireWidth(double width)
    {
        var clamped = SteppedWireWidth(width);
        UpdateSelectedWires(wire => wire with
        {
            Width = clamped,
        });
    }

    /// <summary>Sets the stroke width live like <see cref="SetWireWidth"/>; <see cref="CompletePendingEdit"/> records the whole drag as one undo step.</summary>
    public void UpdateWireWidth(double width)
    {
        var clamped = SteppedWireWidth(width);
        var wires = SelectedWires;
        if (wires.All(wire => wire.Width == clamped))
        {
            return;
        }

        ContinuePendingEdit(PendingEditKind.WireWidth, wires.Select(wire => wire.Id));
        foreach (var wire in wires)
        {
            Document.ReplaceWire(wire with
            {
                Width = clamped,
            });
        }

        Notify(DiagramEditorChanges.Content | DiagramEditorChanges.Commands);
    }

    public void SetArrowStart(bool enabled) => UpdateSelectedWires(wire => wire with
    {
        ArrowStart = enabled,
    });

    public void SetArrowEnd(bool enabled) => UpdateSelectedWires(wire => wire with
    {
        ArrowEnd = enabled,
    });

    /// <summary>Swaps the ends of every selected wire.</summary>
    public void ReverseWires() => UpdateSelectedWires(wire => wire with
    {
        From = wire.To,
        To = wire.From,
    });

    private DiagramWire CreateWire(DiagramWireEnd from, DiagramWireEnd to)
    {
        ValidateEnd(from);
        ValidateEnd(to);
        return new DiagramWire
        {
            Id = Document.NextWireId(),
            From = from,
            To = to,
            Routing = settings.DefaultWireRouting,
        };
    }

    private void ValidateEnd(DiagramWireEnd end)
    {
        ArgumentNullException.ThrowIfNull(end);
        switch (end)
        {
            case DiagramWireEnd.Attached attached when Document.GetNode(attached.NodeId).IsSection:
                throw new ArgumentException($"Wires cannot attach to section '{attached.NodeId}'.", nameof(end));
            case DiagramWireEnd.Loose loose when !double.IsFinite(loose.Point.X) || !double.IsFinite(loose.Point.Y):
                throw new ArgumentException("A loose wire end must be a finite point.", nameof(end));
        }
    }

    // Text has no fill, so a shape grown from text takes the last shape colour instead.
    private DiagramColor NewEndColor(DiagramNodeKind kind, DiagramNode source)
    {
        if (kind == DiagramNodeKind.Text)
        {
            return DiagramColor.Gray;
        }

        return source.Kind == DiagramNodeKind.Text ? LastNodeColor : source.Color;
    }

    private static double SteppedWireWidth(double width)
    {
        if (!double.IsFinite(width))
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be finite.");
        }

        var stepped = Math.Round(width / DiagramWire.WidthStep, MidpointRounding.AwayFromZero) * DiagramWire.WidthStep;
        return Math.Clamp(stepped, DiagramWire.MinWidth, DiagramWire.MaxWidth);
    }

    /// <summary>Zero-size boxes at the wire's loose ends, so bounds unions count them like corners.</summary>
    private static IEnumerable<GeoRect> LooseEndBoxes(DiagramWire wire)
    {
        if (wire.From is DiagramWireEnd.Loose from)
        {
            yield return new GeoRect(from.Point.X, from.Point.Y, 0, 0);
        }

        if (wire.To is DiagramWireEnd.Loose to)
        {
            yield return new GeoRect(to.Point.X, to.Point.Y, 0, 0);
        }
    }

    private static bool HasLooseEnd(DiagramWire wire) => wire.From is DiagramWireEnd.Loose || wire.To is DiagramWireEnd.Loose;

    private static DiagramWire ShiftLooseEnds(DiagramWire wire, GeoPoint offset) => wire with
    {
        From = ShiftLooseEnd(wire.From, offset),
        To = ShiftLooseEnd(wire.To, offset),
    };

    private static DiagramWireEnd ShiftLooseEnd(DiagramWireEnd end, GeoPoint offset) =>
        end is DiagramWireEnd.Loose loose ? new DiagramWireEnd.Loose(loose.Point + offset) : end;

    private void UpdateSelectedWires(Func<DiagramWire, DiagramWire> change)
    {
        SettleLiveEdits();
        var wires = SelectedWires;
        if (wires.Count == 0)
        {
            return;
        }

        foreach (var wire in wires)
        {
            Document.ReplaceWire(change(wire));
        }

        CommitAndNotify(DiagramEditorChanges.Content);
    }
}
