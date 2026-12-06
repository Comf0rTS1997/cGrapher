using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Tests.Interaction;

/// <summary>Canvas controller on a 1000 x 800 viewport with the camera at 100 % and screen equal to world.</summary>
internal sealed class CanvasTestRig
{
    public const double ViewportWidth = 1000;
    public const double ViewportHeight = 800;
    public const double FrameMs = 16.7;

    /// <summary>The Windows default double-click time and box.</summary>
    public const double DoubleClickMs = 500;
    public const double DoubleClickBox = 4;

    private const double InputIntervalMs = 16;
    private const int SafetyFrames = 2000;

    // Plain presses come this long after the previous input, so separate clicks never pair into a double click.
    private const double SeparatePressGapMs = DoubleClickMs * 2;

    private double clock;
    private double lastPressMs;

    public CanvasTestRig()
    {
        Editor = TestDiagrams.NewEditor(Settings);
        Canvas = new CanvasInteraction(Editor, View, Camera, new CameraAnimator(Camera), new CameraPanTracker(), new CanvasTestLabels(), DoubleClickLimits);
        Canvas.ViewportResized(ViewportWidth, ViewportHeight);
        Camera.Set(1, default);
        Canvas.ShapePickerRequested += (_, args) => PickerRequests.Add(args);
        Canvas.ShapePickerClosed += (_, _) => PickerClosedCount++;
        Canvas.LabelEditRequested += (_, args) => LabelEdits.Add(args.ObjectId);
        Canvas.LabelEditCommitRequested += (_, _) => CommitRequestCount++;
        Canvas.ContextMenuRequested += (_, args) => ContextMenus.Add(args);
        Canvas.FocusRequested += (_, _) => FocusRequestCount++;
        Canvas.TickRequested += (_, _) => TickRequestCount++;
        Canvas.RedrawRequested += (_, _) => RedrawCount++;
    }

    public static CanvasDoubleClickLimits DoubleClickLimits { get; } = new(DoubleClickMs, DoubleClickBox, DoubleClickBox);

    public EditorSettings Settings { get; } = new();

    public DiagramEditor Editor { get; }

    public CanvasViewState View { get; } = new();

    public CameraState Camera { get; } = new();

    public CanvasInteraction Canvas { get; }

    /// <summary>Device every following pointer event comes from.</summary>
    public CanvasPointerDevice Device { get; set; }

    public List<CanvasPickerRequestedEventArgs> PickerRequests { get; } = [];

    public List<string> LabelEdits { get; } = [];

    public List<CanvasContextMenuRequestedEventArgs> ContextMenus { get; } = [];

    public int PickerClosedCount { get; private set; }

    public int CommitRequestCount { get; private set; }

    public int FocusRequestCount { get; private set; }

    public int TickRequestCount { get; private set; }

    public int RedrawCount { get; private set; }

    public string AddNode(DiagramNodeKind kind, double x, double y, double width, double height)
    {
        var id = Editor.AddNode(kind, new GeoPoint(x + (width / 2), y + (height / 2))).Id;
        Editor.SetNodeGeometry(id, new GeoRect(x, y, width, height));
        Editor.ClearSelection();
        return id;
    }

    public string AddRect(double x, double y, double width, double height) => AddNode(DiagramNodeKind.Rectangle, x, y, width, height);

    public string AddSection(double x, double y, double width, double height) => AddNode(DiagramNodeKind.Section, x, y, width, height);

    public string AddWire(string fromId, DiagramPortSide fromSide, string toId, DiagramPortSide toSide)
    {
        var id = Editor.AddWire(new DiagramWireEnd.Attached(fromId, fromSide), new DiagramWireEnd.Attached(toId, toSide)).Id;
        Editor.ClearSelection();
        return id;
    }

    public DiagramNode Node(string id) => Editor.Document.GetNode(id);

    public void Press(double x, double y) => Press(x, y, CanvasPointerButton.Left, CanvasModifiers.None);

    public void Press(double x, double y, CanvasModifiers modifiers) => Press(x, y, CanvasPointerButton.Left, modifiers);

    public void Press(double x, double y, CanvasPointerButton button, CanvasModifiers modifiers)
    {
        clock += SeparatePressGapMs;
        PressNow(x, y, button, modifiers);
    }

    /// <summary>Left press exactly the interval after the previous press, so it can complete a double click.</summary>
    public void PressAfter(double sinceLastPressMs, double x, double y) => PressAfter(sinceLastPressMs, x, y, CanvasPointerButton.Left);

    public void PressAfter(double sinceLastPressMs, double x, double y, CanvasPointerButton button)
    {
        var at = lastPressMs + sinceLastPressMs;
        Assert.True(at >= clock, "The press would go back in time.");
        clock = at - InputIntervalMs;
        PressNow(x, y, button, CanvasModifiers.None);
    }

    /// <summary>Two left clicks at the point, the second well within the double-click time.</summary>
    public void DoubleClick(double x, double y)
    {
        Click(x, y);
        PressAfter(InputIntervalMs * 2, x, y);
        Release(x, y);
    }

    public void Move(double x, double y) => Move(x, y, CanvasModifiers.None);

    public void Move(double x, double y, CanvasModifiers modifiers) => Canvas.PointerMoved(Input(x, y, modifiers));

    public void Release(double x, double y) => Release(x, y, CanvasModifiers.None);

    public void Release(double x, double y, CanvasModifiers modifiers) => Canvas.PointerReleased(Input(x, y, modifiers));

    public void Click(double x, double y) => Click(x, y, CanvasModifiers.None);

    public void Click(double x, double y, CanvasModifiers modifiers)
    {
        Press(x, y, modifiers);
        Release(x, y, modifiers);
    }

    public void Drag(double fromX, double fromY, double toX, double toY) => Drag(fromX, fromY, toX, toY, CanvasModifiers.None);

    /// <summary>Press, a halfway move, the final move and release, all with the same modifiers.</summary>
    public void Drag(double fromX, double fromY, double toX, double toY, CanvasModifiers modifiers)
    {
        Press(fromX, fromY, modifiers);
        Move((fromX + toX) / 2, (fromY + toY) / 2, modifiers);
        Move(toX, toY, modifiers);
        Release(toX, toY, modifiers);
    }

    public bool Key(CanvasKey key) => Canvas.KeyDown(key, CanvasModifiers.None);

    public bool Key(CanvasKey key, CanvasModifiers modifiers) => Canvas.KeyDown(key, modifiers);

    public void Wheel(double x, double y, double deltaX, double deltaY, CanvasModifiers modifiers) =>
        Canvas.PointerWheelChanged(new CanvasWheelInput(new GeoPoint(x, y), deltaX, deltaY, CanvasWheelDeltaMode.Pixel, modifiers));

    public void Advance(double milliseconds) => clock += milliseconds;

    /// <summary>Ticks reference frames until the canvas needs no more; returns the frame count.</summary>
    public int TickUntilIdle()
    {
        var frames = 0;
        while (Canvas.Tick(FrameMs))
        {
            frames++;
            Assert.True(frames < SafetyFrames, "The canvas never stopped asking for frames.");
        }

        return frames;
    }

    private void PressNow(double x, double y, CanvasPointerButton button, CanvasModifiers modifiers)
    {
        var input = Input(x, y, modifiers);
        lastPressMs = input.TimestampMs;
        Canvas.PointerPressed(button, input);
    }

    private CanvasPointerInput Input(double x, double y, CanvasModifiers modifiers)
    {
        clock += InputIntervalMs;
        return new CanvasPointerInput(new GeoPoint(x, y), modifiers, clock)
        {
            Device = Device,
        };
    }
}
