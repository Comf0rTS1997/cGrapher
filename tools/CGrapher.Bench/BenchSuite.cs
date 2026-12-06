using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Serialization;
using CGrapher.Core.Settings;

namespace CGrapher.Bench;

/// <summary>Core benchmarks of one generated diagram, driven through the public editor and canvas controller like the app drives them.</summary>
internal sealed partial class BenchSuite
{
    private const double ViewportWidth = 1600;
    private const double ViewportHeight = 1000;
    private const double FullZoom = 1;

    // Inputs come one frame apart; presses come well after the previous input, so they never pair into a double click.
    private const double InputIntervalMs = 16;
    private const double PressGapMs = 1000;
    private const double DoubleClickBox = 4;

    private readonly string size;
    private readonly string json;
    private readonly List<BenchResult> results = [];
    private readonly DiagramFileSerializer serializer = new();
    private readonly DiagramEditor editor;
    private readonly CameraState camera = new();
    private readonly CanvasViewState view = new();
    private readonly CanvasInteraction canvas;
    private readonly BenchText text = new();
    private double clock;

    private BenchSuite(string size, string json)
    {
        this.size = size;
        this.json = json;
        editor = new DiagramEditor(new EditorSettings(), serializer);
        canvas = new CanvasInteraction(editor, view, camera, new CameraAnimator(camera), new CameraPanTracker(), text, new CanvasDoubleClickLimits(PressGapMs / 2, DoubleClickBox, DoubleClickBox));
    }

    /// <summary>Runs every Core benchmark on the diagram JSON and returns the summaries in run order.</summary>
    public static IReadOnlyList<BenchResult> Run(string size, string json)
    {
        var suite = new BenchSuite(size, json);
        suite.RunFiles();
        suite.Reload();
        suite.canvas.ViewportResized(ViewportWidth, ViewportHeight);
        suite.RunHover();
        suite.RunGestures();
        suite.RunSelectAll();
        suite.RunHistory();
        suite.RunQueries();
        suite.RunMemory();
        return suite.results;
    }

    private BenchSamples Samples(string name) => new(size, name);

    private void Add(BenchResult result)
    {
        results.Add(result);
        Console.WriteLine(BenchReport.Line(result));
    }

    private void Reload()
    {
        editor.Load(json);
        ZoomAt(FullZoom, ContentCenter());
    }

    private GeoRect ContentBounds() => editor.ContentBounds ?? throw new InvalidOperationException("The benchmark diagram is empty.");

    private GeoPoint ContentCenter() => ContentBounds().Center;

    private void ZoomAt(double zoom, GeoPoint worldCenter) => camera.Set(zoom, camera.ViewportCenter - (worldCenter * zoom));

    private double FitZoom() => CameraMath.FitZoom(ContentBounds(), ViewportWidth, ViewportHeight);

    private GeoPoint Screen(GeoPoint world) => camera.WorldToScreen(world);

    private void Press(GeoPoint screen)
    {
        clock += PressGapMs;
        canvas.PointerPressed(CanvasPointerButton.Left, Input(screen));
    }

    private void Move(GeoPoint screen) => canvas.PointerMoved(Input(screen));

    private void Release(GeoPoint screen) => canvas.PointerReleased(Input(screen));

    private CanvasPointerInput Input(GeoPoint screen)
    {
        clock += InputIntervalMs;
        return new CanvasPointerInput(screen, CanvasModifiers.None, clock);
    }

    /// <summary>The visible node closest to the viewport centre that matches, so gestures start on screen at the current zoom.</summary>
    private DiagramNode VisibleNode(Func<DiagramNode, bool> match)
    {
        var center = camera.CenterWorld;
        return editor.Document.Nodes
            .Where(node => match(node) && camera.VisibleWorldBounds.Contains(node.Bounds))
            .MinBy(node => node.Center.DistanceTo(center))
            ?? throw new InvalidOperationException("No matching node is visible.");
    }
}
