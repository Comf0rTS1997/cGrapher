using System.Globalization;
using CGrapher.Core.Geometry;
using CGrapher.Core.History;
using CGrapher.Core.Interaction;
using CGrapher.Core.Snapping;

namespace CGrapher.Bench;

internal sealed partial class BenchSuite
{
    private const int SelectAllIterations = 5;
    private const int OverlayIterations = 10;
    private const int NudgeBursts = 3;
    private const int NudgesPerBurst = 20;
    private const int SelectAllDragSteps = 30;
    private const int HistoryIterations = 20;
    private const int BigUndoIterations = 5;
    private const int GuideIterations = 200;
    private const int MemoryCommits = HistoryStack.Limit;
    private const double BytesPerMegabyte = 1024 * 1024;

    private void RunSelectAll()
    {
        Reload();
        var selectAll = Samples("select all (Ctrl+A)");
        for (var i = 0; i < SelectAllIterations; i++)
        {
            editor.ClearSelection();
            selectAll.Time(() => canvas.KeyDown(CanvasKey.A, CanvasModifiers.Control));
        }

        Add(selectAll.Result());
        Add(Samples("overlay build, all selected (per frame)").Repeat(1, OverlayIterations, () => canvas.GetOverlay()));
        var nudges = Samples("nudge all (per arrow key)");
        var commits = Samples("nudge all commit (membership + history)");
        for (var burst = 0; burst < NudgeBursts; burst++)
        {
            for (var i = 0; i < NudgesPerBurst; i++)
            {
                nudges.Time(() => canvas.KeyDown(CanvasKey.Right, CanvasModifiers.None));
            }

            commits.Time(editor.CompleteNudge);
        }

        Add(nudges.Result());
        Add(commits.Result());
        DragAll();
    }

    private void DragAll()
    {
        var lead = VisibleNode(node => !node.IsSection && node.ParentId is null);
        var point = Screen(lead.Center);
        var moves = Samples("drag all selected (per pointer move)");
        Press(point);
        for (var i = 0; i < SelectAllDragSteps; i++)
        {
            point += new GeoPoint(DragStepPixels, 0);
            var next = point;
            moves.Time(() => Move(next));
        }

        Add(moves.Result());
        var end = point;
        Add(Samples("drag all selected release").Repeat(0, 1, () => Release(end)));
        var undo = Samples("undo whole-diagram move");
        var redo = Samples("redo whole-diagram move");
        for (var i = 0; i < BigUndoIterations; i++)
        {
            undo.Time(editor.Undo);
            redo.Time(editor.Redo);
        }

        Add(undo.Result());
        Add(redo.Result());
    }

    private void RunHistory()
    {
        Reload();
        var node = VisibleNode(candidate => !candidate.IsSection);
        var commit = Samples("commit one-shape edit");
        for (var i = 0; i < HistoryIterations; i++)
        {
            var bounds = editor.Document.GetNode(node.Id).Bounds.Offset(EditShift, 0);
            commit.Time(() => editor.SetNodeGeometry(node.Id, bounds));
        }

        Add(commit.Result());
        Add(Samples("undo one-shape edit").Repeat(0, HistoryIterations, editor.Undo));
        Add(Samples("redo one-shape edit").Repeat(0, HistoryIterations, editor.Redo));
        var moving = new HashSet<string>(StringComparer.Ordinal) { node.Id };
        var box = node.Bounds;
        Add(Samples("smart guides (per update)").Repeat(1, GuideIterations, () => SnapGuides.Align(box, editor.Document.Nodes, moving, FullZoom)));
    }

    // Retained memory of a full undo history of one-shape edits, measured after full collections.
    private void RunMemory()
    {
        Reload();
        var nodes = editor.Document.Nodes.Where(node => !node.IsSection).Select(node => node.Id).ToArray();
        var before = GC.GetTotalMemory(true);
        for (var i = 0; i < MemoryCommits; i++)
        {
            var id = nodes[(i * nodes.Length / MemoryCommits) % nodes.Length];
            editor.SetNodeGeometry(id, editor.Document.GetNode(id).Bounds.Offset(EditShift, 0));
        }

        var after = GC.GetTotalMemory(true);
        var retained = (after - before) / BytesPerMegabyte;
        Add(BenchResult.Value(size, string.Create(CultureInfo.InvariantCulture, $"memory retained by {MemoryCommits} undo steps"), string.Create(CultureInfo.InvariantCulture, $"{retained:0.0} MB")));
        Add(BenchResult.Value(size, string.Create(CultureInfo.InvariantCulture, $"managed heap after {MemoryCommits} undo steps"), string.Create(CultureInfo.InvariantCulture, $"{after / BytesPerMegabyte:0.0} MB")));
    }
}
