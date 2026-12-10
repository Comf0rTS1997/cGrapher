using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Settings;
using CGrapher.Core.Spatial;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

/// <summary>The spatial index answers area queries exactly like a scan of the document, through every kind of edit.</summary>
public sealed class SpatialIndexTests
{
    private const int Seed = 1204;
    private const int EditCount = 400;
    private const int GridColumns = 12;
    private const double Spacing = 300;
    private const double SpatialGridSpan = 20000;

    // Half the canvas's widest selection halo beyond the stroke; the footprint covers this much around the drawn route.
    private const double HaloReach = 4;
    private const int RouteSamples = 256;
    private const double SampleStep = 128;
    private const double FarAway = 50000;

    // Union recomputes edges as origin plus size, which can land an ulp short.
    private const double RoundingSlack = 1e-6;
    private const double ReviewerDistance = 100000;
    private const double LongLabelWidth = 1500;
    private const int MaxLabelLength = 40;
    private const int AllocationRounds = 50;

    private static readonly double[] sweepDistances = [300, 5000, ReviewerDistance];
    private static readonly (double X, double Y)[] sweepDirections = [(1, 0), (0, 1), (1, 1), (-.4, 1)];
    private static readonly double[] sweepWidths = [DiagramWire.MinWidth, DiagramWire.MaxWidth];

    [Fact]
    public void AreaQueriesReturnOverlappingNodesAndWiresInZOrder()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0)).Id;
        var far = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(5000, 5000)).Id;
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 0)).Id;
        var wire = editor.AddWire(Attached(a), Attached(b)).Id;

        var nodes = editor.Spatial.NodesIntersecting(new GeoRect(-100, -100, 600, 200));
        var wires = editor.Spatial.WiresIntersecting(new GeoRect(150, -10, 50, 20));

        Assert.Equal([a, b], nodes.Select(node => node.Id));
        Assert.Equal([wire], wires.Select(entry => entry.Wire.Id));
        Assert.Equal([far], editor.Spatial.NodesIntersecting(new GeoRect(4990, 4990, 20, 20)).Select(node => node.Id));
    }

    [Fact]
    public void FillImageCaptionsCountAsPartOfTheNode()
    {
        var node = Rect("n1", 0, 0, 100, 60) with { ImageId = "i1", ImageMode = DiagramImageMode.Fill };

        var bounds = SpatialIndex.NodeBounds(node);

        Assert.True(bounds.Bottom > node.Bounds.Bottom);
        Assert.True(bounds.X < node.X);
    }

    [Fact]
    public void MovingANodeReroutesOnlyItsWiresAndReportsBothAreas()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0)).Id;
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 0)).Id;
        var c = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 400)).Id;
        var moved = editor.AddWire(Attached(a), Attached(b)).Id;
        var kept = editor.AddWire(Attached(a), Attached(c)).Id;
        var before = editor.Spatial.Wires.ToDictionary(entry => entry.Wire.Id);
        var areas = new List<GeoRect>();
        editor.Spatial.Changed += (_, args) => areas.AddRange(args.Nodes.Select(change => change.Bounds));

        editor.SetNodeGeometry(b, editor.Document.GetNode(b).Bounds.Offset(0, 1000));
        var after = editor.Spatial.Wires.ToDictionary(entry => entry.Wire.Id);

        Assert.NotSame(before[moved], after[moved]);
        Assert.Same(before[kept], after[kept]);
        Assert.Equal([moved, kept], editor.Spatial.WiresAttachedTo(a).Select(entry => entry.Wire.Id));
        Assert.Equal([moved], editor.Spatial.WiresAttachedTo(b).Select(entry => entry.Wire.Id));
        Assert.Equal(WireRouter.Build(editor.Document, after[moved].Wire).Terminals, after[moved].Geometry.Terminals);
        Assert.Contains(areas, area => area.Contains(new GeoPoint(400, 0)));
        Assert.Contains(areas, area => area.Contains(new GeoPoint(400, 1000)));
    }

    [Fact]
    public void LongWiresAreFoundEverywhereAlongThem()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0)).Id;
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(SpatialGridSpan, 0)).Id;
        var wire = editor.AddWire(new DiagramWireEnd.Attached(a, DiagramPortSide.East), new DiagramWireEnd.Attached(b, DiagramPortSide.West)).Id;

        var middle = editor.Spatial.WiresIntersecting(new GeoRect(SpatialGridSpan / 2, -5, 10, 10));

        Assert.Equal([wire], middle.Select(entry => entry.Wire.Id));
        Assert.Same(editor.Spatial.FindWire(wire), middle[0]);
        Assert.Null(editor.Spatial.FindWire("missing"));
    }

    [Fact]
    public void ALongDiagonalWireIsFoundAlongItsRouteOnly()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0)).Id;
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(SpatialGridSpan, SpatialGridSpan)).Id;
        var wire = editor.AddWire(Attached(a), Attached(b)).Id;
        editor.SetWireRouting(DiagramRouting.Straight);

        var onRoute = editor.Spatial.WiresIntersecting(new GeoRect(SpatialGridSpan / 2, SpatialGridSpan / 2, 10, 10));
        var insideItsBoxOnly = editor.Spatial.WiresIntersecting(new GeoRect(SpatialGridSpan * .9, SpatialGridSpan * .1, 10, 10));

        Assert.Equal([wire], onRoute.Select(entry => entry.Wire.Id));
        Assert.Empty(insideItsBoxOnly);
    }

    [Fact]
    public void TheFootprintCoversTheReviewersFarCurvedWire()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", 100, ReviewerDistance, 100, 50)]);
        document.AddWire(Wire("w1", Attached("a", DiagramPortSide.East), Attached("b", DiagramPortSide.West)) with { Routing = DiagramRouting.Curved, Width = DiagramWire.MinWidth });

        var entry = Assert.Single(new SpatialIndex(document).Wires);

        Assert.True(entry.Geometry.PolylineDeviation > HaloReach, "The case only matters when the polyline cuts the curve by more than the halo.");
        AssertFootprintCoversRoute(entry);
    }

    [Fact]
    public void FootprintsCoverEveryRouteWithItsStrokeAndHalo()
    {
        foreach (var distance in sweepDistances)
        {
            foreach (var (x, y) in sweepDirections)
            {
                foreach (var entry in new SpatialIndex(SweepDocument(distance * x, distance * y)).Wires)
                {
                    AssertFootprintCoversRoute(entry);
                }
            }
        }
    }

    [Fact]
    public void LongLabelsAreFiledAtTheirMeasuredWidth()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", 600, 0, 100, 50)]);
        document.AddWire(Wire("w1", Attached("a", DiagramPortSide.East), Attached("b", DiagramPortSide.West)) with { Label = "long", Routing = DiagramRouting.Straight });
        var index = new SpatialIndex(document);
        var anchor = index.FindWire("w1")!.Geometry.LabelAnchor;
        var chipEnd = new GeoRect(anchor.X + (LongLabelWidth / 2) - 10, anchor.Y - 1, 2, 2);
        Assert.IsType<WireLabelFixedMeasurer>(index.LabelMeasurer);
        Assert.Empty(index.WiresIntersecting(chipEnd));

        index.UseLabelMeasurer(new FixedWidthLabels(LongLabelWidth));

        Assert.Equal(["w1"], index.WiresIntersecting(chipEnd).Select(entry => entry.Wire.Id));
        Assert.True(index.FindWire("w1")!.Bounds.Contains(chipEnd));
    }

    [Fact]
    public void ANewLabelMeasurerRefilesLabelledWiresAndKeepsTheirRoutes()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", 600, 0, 100, 50)]);
        document.AddWire(Wire("labelled", Attached("a"), Attached("b")) with { Label = "label" });
        document.AddWire(Wire("plain", Attached("b"), Attached("a")));
        var index = new SpatialIndex(document);
        var before = index.Wires.ToArray();
        var reported = new List<SpatialWireEntry>();
        index.Changed += (_, args) => reported.AddRange(args.Wires);

        index.UseLabelMeasurer(new FixedWidthLabels(LongLabelWidth));
        var after = index.Wires.ToArray();

        Assert.NotSame(before[0], after[0]);
        Assert.Same(before[0].Geometry, after[0].Geometry);
        Assert.Same(before[1], after[1]);
        Assert.Equal([before[0], after[0]], reported);
    }

    [Fact]
    public void LabelsAreMeasuredWithTheIndexTextMetricsAndRefiledWhenTheyChange()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", 600, 0, 100, 50)]);
        document.AddWire(Wire("labelled", Attached("a"), Attached("b")) with { Label = "label" });
        document.AddWire(Wire("sized", Attached("b"), Attached("a")) with { Label = "label", TextStyle = DiagramTextStyle.Plain with { FontSize = 30 } });
        var index = new SpatialIndex(document);
        var labels = new FontWidthLabels();
        index.UseLabelMeasurer(labels);
        Assert.Same(DiagramTextMetrics.Default, index.TextMetrics);
        var before = index.Wires.ToArray();
        var larger = new DiagramTextMetrics(DiagramTextMetrics.DefaultFontFamily, 28);

        index.UseTextMetrics(larger);
        var after = index.Wires.ToArray();

        Assert.Same(larger, index.TextMetrics);
        Assert.Same(larger, labels.LastMetrics);
        Assert.Equal([12d, 30, 24, 30], labels.FontSizes);
        Assert.NotSame(before[0], after[0]);
        Assert.Same(before[0].Geometry, after[0].Geometry);
        index.UseTextMetrics(larger);
        _ = index.Wires;
        Assert.Equal(4, labels.FontSizes.Count);
    }

    [Fact]
    public void ChipsTallerThanTheLabelBoxAreFiledAtTheirHeight()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", 600, 0, 100, 50)]);
        document.AddWire(Wire("w1", Attached("a", DiagramPortSide.East), Attached("b", DiagramPortSide.West)) with { Label = "label", Routing = DiagramRouting.Straight });
        var index = new SpatialIndex(document);
        var anchor = index.FindWire("w1")!.Geometry.LabelAnchor;
        var belowLabelBox = new GeoRect(anchor.X - 1, anchor.Y + 32, 2, 2);
        Assert.Empty(index.WiresIntersecting(belowLabelBox));

        document.ReplaceWire(document.GetWire("w1").WithTextStyle(DiagramTextStyle.Plain with { FontSize = 48 }));

        Assert.Equal(["w1"], index.WiresIntersecting(belowLabelBox).Select(entry => entry.Wire.Id));
    }

    [Fact]
    public void TheEditorHandsDefaultFontChangesToItsIndex()
    {
        var settings = new EditorSettings();
        var editor = NewEditor(settings);
        Assert.Same(settings.TextMetrics, editor.Spatial.TextMetrics);

        settings.DefaultFontSize = 20;
        Assert.Same(settings.TextMetrics, editor.Spatial.TextMetrics);
        settings.DefaultFontFamily = "Georgia";

        Assert.Same(settings.TextMetrics, editor.Spatial.TextMetrics);
        Assert.Equal(("Georgia", 20d), (editor.Spatial.TextMetrics.DefaultFamily, editor.Spatial.TextMetrics.DefaultSize));
    }

    [Fact]
    public void AMeasurerReturningAnInvalidWidthFailsLoudly()
    {
        var document = Document([Rect("a", 0, 0, 100, 50)]);
        document.AddWire(Wire("w1", Attached("a"), Loose(500, 500)) with { Label = "label" });
        var index = new SpatialIndex(document);

        index.UseLabelMeasurer(new FixedWidthLabels(double.NaN));

        Assert.Throws<InvalidOperationException>(() => index.Wires);
    }

    [Fact]
    public void BufferedQueriesAllocateNothingOnceWarm()
    {
        var editor = NewEditor();
        PopulateGrid(editor);
        var area = new GeoRect(0, 0, Spacing * 3, Spacing * 2);
        var nodes = new List<DiagramNode>();
        var wires = new List<SpatialWireEntry>();
        var loner = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(FarAway, FarAway));
        editor.Spatial.NodesIntersecting(area, nodes);
        editor.Spatial.WiresIntersecting(area, wires);
        _ = editor.HitTester.NodeAt(loner.Center, 1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < AllocationRounds; i++)
        {
            editor.Spatial.NodesIntersecting(area, nodes);
            editor.Spatial.WiresIntersecting(area, wires);
            _ = editor.HitTester.NodeAt(loner.Center, 1);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(editor.Spatial.NodesIntersecting(area), nodes);
        Assert.Equal(editor.Spatial.WiresIntersecting(area), wires);
        Assert.NotEmpty(wires);
    }

    [Fact]
    public void TheWireListCannotBeChangedFromOutside()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0)).Id;
        editor.AddWire(Attached(a), Loose(500, 500));

        Assert.False(editor.Spatial.Wires is SpatialWireEntry[] or List<SpatialWireEntry>);
        Assert.False(editor.Spatial.Wires[0].Footprint is GeoRect[] or List<GeoRect>);
    }

    [Fact]
    public void QueriesAndChangeReportsMatchABruteForceScanThroughRandomEdits()
    {
        var editor = NewEditor();
        var random = new Random(Seed);
        PopulateGrid(editor);
        var reports = new List<SpatialChangedEventArgs>();
        editor.Spatial.Changed += (_, args) => reports.Add(args);

        for (var step = 0; step < EditCount; step++)
        {
            foreach (var edit in RandomEdit(editor, random))
            {
                ApplyAndCheck(editor, edit, reports, RandomArea(random));
            }
        }
    }

    private static DiagramNodeKind KindOf(int i) => i % 7 == 0 ? DiagramNodeKind.Section : DiagramNodeKind.RoundedRectangle;

    private static GeoPoint Cell(int i) => new((i % GridColumns) * Spacing, (i / GridColumns) * Spacing);

    private static GeoPoint RandomPoint(Random random) => new(random.NextDouble() * GridColumns * Spacing, random.NextDouble() * 4 * Spacing);

    private static GeoRect RandomArea(Random random) =>
        new((random.NextDouble() * GridColumns * Spacing) - Spacing, (random.NextDouble() * 4 * Spacing) - Spacing, random.NextDouble() * 2000, random.NextDouble() * 1000);

    private static void PopulateGrid(DiagramEditor editor)
    {
        var ids = Enumerable.Range(0, GridColumns * 4).Select(i => editor.AddNode(KindOf(i), Cell(i)).Id).ToArray();
        var shapes = ids.Where(id => !editor.Document.GetNode(id).IsSection).ToArray();
        for (var i = 1; i < shapes.Length; i += 2)
        {
            editor.AddWire(Attached(shapes[i - 1]), Attached(shapes[i]));
        }
    }

    /// <summary>Two nodes and a wire for every pair of port sides, routing and width between them.</summary>
    private static DiagramDocument SweepDocument(double dx, double dy)
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", dx, dy, 100, 50)]);
        var sides = Enum.GetValues<DiagramPortSide>();
        foreach (var from in sides)
        {
            foreach (var to in sides)
            {
                foreach (var routing in Enum.GetValues<DiagramRouting>())
                {
                    foreach (var width in sweepWidths)
                    {
                        var id = $"w{document.Wires.Count}";
                        document.AddWire(Wire(id, Attached("a", from), Attached("b", to)) with { Routing = routing, Width = width, Label = "label" });
                    }
                }
            }
        }

        return document;
    }

    // Every sampled point of the drawn route must sit inside one footprint box deep enough to hold its stroke and halo.
    private static void AssertFootprintCoversRoute(SpatialWireEntry entry)
    {
        var reach = (entry.Wire.Width / 2) + HaloReach;
        foreach (var point in Densify(entry.Geometry.Path.Flatten(RouteSamples)[0]))
        {
            if (!HoldsInOnePiece(entry.Footprint, point, reach) || Inset(entry.Bounds, point) < reach)
            {
                Assert.Fail($"Wire {entry.Wire.Id} ({entry.Wire.Routing}, width {entry.Wire.Width}) leaves its footprint or bounds at {point}.");
            }
        }

        if (entry.Wire.Label.Length > 0)
        {
            var label = entry.Geometry.LabelBox(WireGeometry.LabelWidth);
            Assert.Contains(label, entry.Footprint);
            Assert.True(entry.Bounds.Inflate(RoundingSlack).Contains(label), $"Wire {entry.Wire.Id} leaves its label outside its bounds.");
        }
    }

    // Flattening keeps straight runs as single segments, so long runs get points in between too.
    private static IEnumerable<GeoPoint> Densify(IReadOnlyList<GeoPoint> points)
    {
        yield return points[0];
        for (var i = 1; i < points.Count; i++)
        {
            var steps = Math.Max(1, (int)Math.Ceiling(points[i - 1].DistanceTo(points[i]) / SampleStep));
            for (var step = 1; step <= steps; step++)
            {
                yield return points[i - 1].Lerp(points[i], (double)step / steps);
            }
        }
    }

    private static bool HoldsInOnePiece(IReadOnlyList<GeoRect> pieces, GeoPoint point, double reach)
    {
        for (var i = 0; i < pieces.Count; i++)
        {
            if (Inset(pieces[i], point) >= reach)
            {
                return true;
            }
        }

        return false;
    }

    private static double Inset(GeoRect box, GeoPoint point) =>
        Math.Min(Math.Min(point.X - box.X, box.Right - point.X), Math.Min(point.Y - box.Y, box.Bottom - point.Y));

    private static Action[] RandomEdit(DiagramEditor editor, Random random)
    {
        var nodes = editor.Document.Nodes;
        var shapes = nodes.Where(node => !node.IsSection).Select(node => node.Id).ToArray();
        var wires = editor.Document.Wires.Select(wire => wire.Id).ToArray();
        if (nodes.Count == 0 || shapes.Length < 2 || wires.Length == 0)
        {
            return [() => AddConnectedPair(editor, random)];
        }

        var target = nodes[random.Next(nodes.Count)].Id;
        var shape = shapes[random.Next(shapes.Length)];
        var wire = wires[random.Next(wires.Length)];
        return random.Next(16) switch
        {
            0 => [() => editor.SetNodeGeometry(target, editor.Document.GetNode(target).Bounds.Offset((random.NextDouble() - .5) * 2000, (random.NextDouble() - .5) * 600))],
            1 => [() => DeleteNode(editor, target)],
            2 => [() => editor.AddNode(DiagramNodeKind.Diamond, RandomPoint(random))],
            3 => [editor.Undo],
            4 => [editor.Redo],
            5 => [() => BringToFront(editor, target)],
            6 => [() => CopyPaste(editor, target)],
            7 => [() => editor.ReconnectWireEnd(wire, RandomRole(random), RandomEnd(random, shapes))],
            8 => [() => SetRouting(editor, wire, (DiagramRouting)random.Next(Enum.GetValues<DiagramRouting>().Length))],
            9 => [() => SetWidth(editor, wire, DiagramWire.MinWidth + (random.Next(11) * DiagramWire.WidthStep))],
            10 => [() => editor.SetLabel(wire, random.Next(2) == 0 ? string.Empty : new string('x', random.Next(1, MaxLabelLength)))],
            11 => [() => editor.SetNodeKind(shape, (DiagramNodeKind)random.Next((int)DiagramNodeKind.Section))],
            12 => [() => editor.Load(editor.Serialize())],
            13 => NewThenLoad(editor),
            14 => [() => editor.AddWire(Attached(shape), Attached(shapes[random.Next(shapes.Length)]))],
            _ => [() => editor.SetLabel(target, random.Next(2) == 0 ? string.Empty : "label")],
        };
    }

    private static void AddConnectedPair(DiagramEditor editor, Random random)
    {
        var a = editor.AddNode(DiagramNodeKind.Ellipse, RandomPoint(random)).Id;
        var b = editor.AddNode(DiagramNodeKind.Hexagon, RandomPoint(random)).Id;
        editor.AddWire(Attached(a), Attached(b));
    }

    private static void DeleteNode(DiagramEditor editor, string id)
    {
        editor.Select(id);
        editor.DeleteSelection();
    }

    private static void BringToFront(DiagramEditor editor, string id)
    {
        editor.Select(id);
        editor.BringToFront();
    }

    private static void CopyPaste(DiagramEditor editor, string id)
    {
        editor.Select(id);
        editor.Copy();
        editor.Paste();
    }

    private static void SetRouting(DiagramEditor editor, string wireId, DiagramRouting routing)
    {
        editor.Select(wireId);
        editor.SetWireRouting(routing);
    }

    private static void SetWidth(DiagramEditor editor, string wireId, double width)
    {
        editor.Select(wireId);
        editor.SetWireWidth(width);
    }

    private static DiagramWireEndRole RandomRole(Random random) => random.Next(2) == 0 ? DiagramWireEndRole.From : DiagramWireEndRole.To;

    private static DiagramWireEnd RandomEnd(Random random, string[] shapes) =>
        random.Next(2) == 0 ? Attached(shapes[random.Next(shapes.Length)]) : new DiagramWireEnd.Loose(RandomPoint(random));

    // Opening a file after New goes through the full rebuild rather than the in-place replacement of a reload.
    private static Action[] NewThenLoad(DiagramEditor editor)
    {
        var json = editor.Serialize();
        return [editor.NewDocument, () => editor.Load(json)];
    }

    private static void ApplyAndCheck(DiagramEditor editor, Action edit, List<SpatialChangedEventArgs> reports, GeoRect area)
    {
        editor.Spatial.Refresh();
        var before = Snapshot.Of(editor.Document);
        reports.Clear();

        edit();
        editor.Spatial.Refresh();

        AssertReportsCoverChanges(before, Snapshot.Of(editor.Document), reports);
        AssertMatchesScan(editor, area);
    }

    // Every node or wire whose drawing changed must be reported with both its old and its new drawing, unless everything was.
    private static void AssertReportsCoverChanges(Snapshot before, Snapshot after, List<SpatialChangedEventArgs> reports)
    {
        if (reports.Any(report => report.Everything))
        {
            return;
        }

        var nodeChanges = reports.SelectMany(report => report.Nodes).ToArray();
        var oldNodes = before.Nodes.ToDictionary(node => node.Id);
        var newNodes = after.Nodes.ToDictionary(node => node.Id);
        foreach (var id in oldNodes.Keys.Union(newNodes.Keys))
        {
            var (old, now) = (oldNodes.GetValueOrDefault(id), newNodes.GetValueOrDefault(id));
            if (!Equals(old, now))
            {
                AssertNodeReported(nodeChanges, old);
                AssertNodeReported(nodeChanges, now);
            }
        }

        var wireChanges = reports.SelectMany(report => report.Wires).ToArray();
        var oldRoutes = before.Routes();
        var newRoutes = after.Routes();
        foreach (var id in oldRoutes.Keys.Union(newRoutes.Keys))
        {
            var (old, now) = (oldRoutes.GetValueOrDefault(id), newRoutes.GetValueOrDefault(id));
            if (old is null || now is null || !Equals(old.Wire, now.Wire) || !old.Polyline.SequenceEqual(now.Polyline))
            {
                AssertWireReported(wireChanges, old);
                AssertWireReported(wireChanges, now);
            }
        }
    }

    private static void AssertNodeReported(SpatialNodeChange[] changes, DiagramNode? node)
    {
        if (node is not null)
        {
            Assert.Contains(new SpatialNodeChange(node.Id, SpatialIndex.NodeBounds(node)), changes);
        }
    }

    private static void AssertWireReported(SpatialWireEntry[] changes, RoutedWire? route)
    {
        if (route is not null)
        {
            Assert.Contains(changes, entry => Equals(entry.Wire, route.Wire) && entry.Geometry.Polyline.SequenceEqual(route.Polyline));
        }
    }

    private static void AssertMatchesScan(DiagramEditor editor, GeoRect area)
    {
        var document = editor.Document;
        var expectedNodes = document.Nodes.Where(node => SpatialIndex.NodeBounds(node).Intersects(area)).Select(node => node.Id);
        Assert.Equal(expectedNodes, editor.Spatial.NodesIntersecting(area).Select(node => node.Id));
        Assert.Equal(document.Wires, editor.Spatial.Wires.Select(entry => entry.Wire));
        foreach (var entry in editor.Spatial.Wires)
        {
            Assert.Equal(WireRouter.Build(document, entry.Wire).Polyline, entry.Geometry.Polyline);
            Assert.Equal(WireRouter.Build(document, entry.Wire).LabelAnchor, entry.Geometry.LabelAnchor);
        }

        var hits = editor.Spatial.WiresIntersecting(area).Select(entry => entry.Wire.Id);
        Assert.Equal(editor.Spatial.Wires.Where(entry => entry.Touches(area)).Select(entry => entry.Wire.Id), hits);
    }

    private sealed record RoutedWire(DiagramWire Wire, IReadOnlyList<GeoPoint> Polyline);

    private sealed record Snapshot(DiagramNode[] Nodes, DiagramWire[] Wires)
    {
        public static Snapshot Of(DiagramDocument document) => new([.. document.Nodes], [.. document.Wires]);

        /// <summary>Every wire routed from scratch against these nodes.</summary>
        public Dictionary<string, RoutedWire> Routes()
        {
            var document = Document(Nodes);
            foreach (var wire in Wires)
            {
                document.AddWire(wire);
            }

            return Wires.ToDictionary(wire => wire.Id, wire => new RoutedWire(wire, WireRouter.Build(document, wire).Polyline));
        }
    }

    private sealed class FixedWidthLabels(double width) : IWireLabelMeasurer
    {
        public double WireLabelWidth(DiagramWire wire, DiagramTextMetrics metrics) => width;
    }

    private sealed class FontWidthLabels : IWireLabelMeasurer
    {
        public List<double> FontSizes { get; } = [];

        public DiagramTextMetrics? LastMetrics { get; private set; }

        public double WireLabelWidth(DiagramWire wire, DiagramTextMetrics metrics)
        {
            LastMetrics = metrics;
            var chip = metrics.WireChip(wire.TextStyle);
            FontSizes.Add(chip.FontSize);
            return (wire.Label.Length * chip.FontSize) + (2 * chip.PaddingX);
        }
    }
}
