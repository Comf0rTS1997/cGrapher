using CGrapher.Core.Geometry;

namespace CGrapher.Bench;

internal sealed partial class BenchSuite
{
    private const int SweepRows = 10;
    private const int SweepColumns = 30;
    private const int EditHoverIterations = 10;
    private const double EditShift = 10;
    private const double Half = .5;

    private void RunHover()
    {
        Reload();
        HoverSweep("hover sweep @100%");
        ZoomAt(FitZoom(), ContentCenter());
        HoverSweep("hover sweep @fit");
        ZoomAt(FullZoom, ContentCenter());
        HoverAfterEdit();
    }

    private void HoverSweep(string name)
    {
        var path = SweepPath();
        Move(path[^1]);
        var samples = Samples(name);
        foreach (var point in path)
        {
            samples.Time(() => Move(point));
        }

        Add(samples.Result());
    }

    // Every edit invalidates the per-revision hit caches, so the first hover after it pays for rebuilding them.
    private void HoverAfterEdit()
    {
        var node = VisibleNode(candidate => !candidate.IsSection);
        var samples = Samples("first hover after an edit @100%");
        var path = SweepPath();
        for (var i = 0; i < EditHoverIterations; i++)
        {
            var shift = i % 2 == 0 ? EditShift : -EditShift;
            editor.SetNodeGeometry(node.Id, editor.Document.GetNode(node.Id).Bounds.Offset(shift, 0));
            var point = path[i];
            samples.Time(() => Move(point));
        }

        Add(samples.Result());
    }

    // Zig-zag rows across the whole viewport, the way a pointer wanders over a canvas.
    private GeoPoint[] SweepPath()
    {
        var points = new List<GeoPoint>();
        for (var row = 0; row < SweepRows; row++)
        {
            var y = (row + Half) / SweepRows * camera.ViewportHeight;
            for (var i = 0; i < SweepColumns; i++)
            {
                var column = row % 2 == 0 ? i : SweepColumns - 1 - i;
                points.Add(new GeoPoint((column + Half) / SweepColumns * camera.ViewportWidth, y));
            }
        }

        return [.. points];
    }
}
