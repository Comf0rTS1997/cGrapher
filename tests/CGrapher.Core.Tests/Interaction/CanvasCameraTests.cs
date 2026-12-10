using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasCameraTests
{
    private const int Precision = 9;

    [Fact]
    public void PlainWheelPansShiftWheelPansSidewaysAndLinesAreScaled()
    {
        var rig = new CanvasTestRig();

        rig.Wheel(500, 400, 0, 100, CanvasModifiers.None);
        AssertPoint(0, -100, rig.Camera.Offset);
        rig.Wheel(500, 400, 0, 100, CanvasModifiers.Shift);
        AssertPoint(-100, -100, rig.Camera.Offset);
        rig.Canvas.PointerWheelChanged(new CanvasWheelInput(new GeoPoint(500, 400), 0, 3, CanvasWheelDeltaMode.Line, CanvasModifiers.None));

        AssertPoint(-100, -148, rig.Camera.Offset);
        Assert.Equal(1, rig.Camera.Zoom);
    }

    [Fact]
    public void ControlWheelZoomsAroundTheCursor()
    {
        var rig = new CanvasTestRig();
        rig.Camera.Set(1, new GeoPoint(37, -12));
        var anchor = new GeoPoint(200, 150);
        var worldUnderCursor = rig.Camera.ScreenToWorld(anchor);

        rig.Wheel(anchor.X, anchor.Y, 0, -100, CanvasModifiers.Control);
        Assert.Equal(1, rig.TickRequestCount);
        rig.TickUntilIdle();

        Assert.Equal(CameraMath.WheelZoomFactor(-100), rig.Camera.Zoom, Precision);
        AssertPoint(worldUnderCursor, rig.Camera.ScreenToWorld(anchor));
        Assert.Equal(rig.Camera.Zoom, rig.View.Zoom);
    }

    [Fact]
    public void ZoomWheelModeZoomsWithoutControlButShiftStillPans()
    {
        var rig = new CanvasTestRig();
        rig.Settings.WheelMode = EditorWheelMode.Zoom;

        rig.Wheel(500, 400, 0, 100, CanvasModifiers.Shift);
        Assert.Equal(1, rig.Camera.Zoom);
        AssertPoint(-100, 0, rig.Camera.Offset);
        rig.Wheel(500, 400, 0, 100, CanvasModifiers.None);
        rig.TickUntilIdle();

        Assert.Equal(CameraMath.WheelZoomFactor(100), rig.Camera.Zoom, Precision);
    }

    [Fact]
    public void WindowsWheelDeltasBecomeDomStylePixels()
    {
        var point = new GeoPoint(1, 2);

        Assert.Equal(new CanvasWheelInput(point, 0, -100, CanvasWheelDeltaMode.Pixel, CanvasModifiers.None), CanvasWheelInput.FromWheelDelta(point, 120, false, CanvasModifiers.None));
        Assert.Equal(new CanvasWheelInput(point, 0, 200, CanvasWheelDeltaMode.Pixel, CanvasModifiers.Control), CanvasWheelInput.FromWheelDelta(point, -240, false, CanvasModifiers.Control));
        Assert.Equal(new CanvasWheelInput(point, 100, 0, CanvasWheelDeltaMode.Pixel, CanvasModifiers.None), CanvasWheelInput.FromWheelDelta(point, 120, true, CanvasModifiers.None));
    }

    [Fact]
    public void ZoomRequestsStepSetAndResetTheCamera()
    {
        var rig = new CanvasTestRig();
        var center = rig.Camera.CenterWorld;

        rig.View.RequestZoomIn();
        rig.TickUntilIdle();
        Assert.Equal(CameraMath.ZoomStepFactor, rig.Camera.Zoom, Precision);
        rig.View.RequestZoomOut();
        rig.TickUntilIdle();
        Assert.Equal(1, rig.Camera.Zoom, Precision);
        rig.View.RequestZoomTo(2);
        Assert.Equal(2, rig.Camera.Zoom);
        Assert.Equal(2, rig.View.Zoom);
        rig.View.RequestReset();
        rig.TickUntilIdle();

        Assert.Equal(1, rig.Camera.Zoom, Precision);
        AssertPoint(center, rig.Camera.CenterWorld);
    }

    [Fact]
    public void FitFramesADocumentOfFreeWiresAndAFreeWireSelection()
    {
        var rig = new CanvasTestRig();
        var wire = rig.Editor.AddWire(Loose(-500, 0), Loose(500, 300)).Id;
        rig.Editor.AddWire(Loose(2000, 0), Loose(2100, 50));

        rig.View.RequestFit();
        rig.TickUntilIdle();
        var fitZoom = rig.Camera.Zoom;
        var fitCenter = rig.Camera.CenterWorld;
        rig.Editor.Select(wire);
        rig.View.RequestFitSelection();
        rig.TickUntilIdle();

        Assert.Equal(CameraMath.FitZoom(new GeoRect(-500, 0, 2600, 300), CanvasTestRig.ViewportWidth, CanvasTestRig.ViewportHeight), fitZoom, Precision);
        AssertPoint(800, 150, fitCenter);
        Assert.Equal(CameraMath.FitZoom(new GeoRect(-500, 0, 1000, 300), CanvasTestRig.ViewportWidth, CanvasTestRig.ViewportHeight), rig.Camera.Zoom, Precision);
        AssertPoint(0, 150, rig.Camera.CenterWorld);
    }

    [Fact]
    public void FitRequestsFrameTheContentOrTheSelection()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        rig.AddRect(900, 0, 100, 50);

        rig.View.RequestFit();
        rig.TickUntilIdle();
        Assert.Equal(CameraMath.FitZoom(new GeoRect(0, 0, 1000, 50), CanvasTestRig.ViewportWidth, CanvasTestRig.ViewportHeight), rig.Camera.Zoom, Precision);
        AssertPoint(500, 25, rig.Camera.CenterWorld);
        rig.Editor.Select(a);
        rig.View.RequestFitSelection();
        rig.TickUntilIdle();

        Assert.Equal(CameraMath.FitMaxZoom, rig.Camera.Zoom, Precision);
        AssertPoint(50, 25, rig.Camera.CenterWorld);
    }

    [Fact]
    public void MiddleButtonPanFlingsIntoInertiaThatStops()
    {
        var rig = new CanvasTestRig();

        Fling(rig);
        AssertPoint(60, 0, rig.Camera.Offset);
        Assert.Equal(1, rig.TickRequestCount);
        var frames = rig.TickUntilIdle();

        Assert.InRange(frames, 2, 500);
        Assert.True(rig.Camera.Offset.X > 60);
        Assert.Equal(0, rig.Camera.Offset.Y);
    }

    [Fact]
    public void ASlowReleaseDoesNotCoastAndAPressStopsCoasting()
    {
        var rig = new CanvasTestRig();
        rig.Press(100, 100, CanvasPointerButton.Middle, CanvasModifiers.None);
        rig.Move(140, 100);
        rig.Advance(CameraPanTracker.ReleaseWindowMs);
        rig.Release(140, 100);
        Assert.False(rig.Canvas.Tick(CanvasTestRig.FrameMs));

        Fling(rig);
        var offset = rig.Camera.Offset;
        rig.Press(700, 700);

        Assert.False(rig.Canvas.Tick(CanvasTestRig.FrameMs));
        Assert.Equal(offset, rig.Camera.Offset);
    }

    [Fact]
    public void SpaceHeldAndThePanToolPanWithTheLeftButton()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);

        Assert.True(rig.Key(CanvasKey.Space));
        rig.Drag(50, 25, 80, 25);
        Assert.True(rig.Canvas.KeyUp(CanvasKey.Space));
        rig.View.ActiveTool = EditorTool.Pan;
        rig.Drag(80, 25, 80, 45);

        AssertPoint(30, 20, rig.Camera.Offset);
        AssertPoint(0, 0, rig.Editor.Document.Nodes[0].Bounds.TopLeft);
    }

    [Fact]
    public void LoadingADocumentFitsItAndANewDocumentReturnsToTheOrigin()
    {
        var rig = new CanvasTestRig();

        rig.Editor.Load(OneNodeDiagram());
        rig.TickUntilIdle();
        Assert.Equal(CameraMath.FitMaxZoom, rig.Camera.Zoom, Precision);
        AssertPoint(1000, 1000, rig.Camera.CenterWorld);
        rig.Editor.NewDocument();
        rig.TickUntilIdle();

        Assert.Equal(1, rig.Camera.Zoom, Precision);
        AssertPoint(0, 0, rig.Camera.CenterWorld);
    }

    [Fact]
    public void TheFirstViewportSizeFitsTheDocumentInstantly()
    {
        var camera = new CameraState();
        var editor = NewEditor();
        var canvas = new CanvasInteraction(editor, new CanvasViewState(), camera, new CameraAnimator(camera), new CameraPanTracker(), new CanvasTestLabels(), CanvasTestRig.DoubleClickLimits);

        editor.Load(OneNodeDiagram());
        canvas.ViewportResized(0, 0);
        canvas.ViewportResized(CanvasTestRig.ViewportWidth, CanvasTestRig.ViewportHeight);

        Assert.Equal(CameraMath.FitMaxZoom, camera.Zoom, Precision);
        AssertPoint(1000, 1000, camera.CenterWorld);
        Assert.False(canvas.Tick(CanvasTestRig.FrameMs));
    }

    // Three 20 px moves 16 ms apart, released while still moving.
    private static void Fling(CanvasTestRig rig)
    {
        rig.Camera.Set(1, default);
        rig.Press(100, 100, CanvasPointerButton.Middle, CanvasModifiers.None);
        rig.Move(120, 100);
        rig.Move(140, 100);
        rig.Move(160, 100);
        rig.Release(160, 100);
    }

    private static string OneNodeDiagram()
    {
        var source = NewEditor();
        source.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(1000, 1000));
        return source.Serialize();
    }
}
