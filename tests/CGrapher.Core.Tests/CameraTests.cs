using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class CameraTests
{
    private const double Frame = 16.7;
    private const int SafetyFrames = 2000;

    [Fact]
    public void ScreenAndWorldConversionsAreInverse()
    {
        var camera = NewCamera();
        camera.Set(2, new GeoPoint(100, 50));

        AssertPoint(50, 25, camera.ScreenToWorld(new GeoPoint(200, 100)));
        AssertPoint(200, 100, camera.WorldToScreen(new GeoPoint(50, 25)));
        AssertRect(-50, -25, 400, 300, camera.VisibleWorldBounds);
    }

    [Fact]
    public void InstantZoomKeepsTheWorldPointUnderTheAnchor()
    {
        var camera = NewCamera();
        camera.Set(1, new GeoPoint(100, 50));
        var anchor = new GeoPoint(300, 200);

        camera.ZoomAt(anchor, 2);

        Assert.Equal(2, camera.Zoom);
        AssertPoint(200, 150, camera.ScreenToWorld(anchor));
    }

    [Fact]
    public void ZoomIsClampedBetweenTenPercentAndFourHundred()
    {
        var camera = NewCamera();
        var anchor = new GeoPoint(300, 200);

        camera.ZoomAt(anchor, 100);
        Assert.Equal(CameraMath.MaxZoom, camera.Zoom);

        camera.ZoomAt(anchor, 1e-6);
        Assert.Equal(CameraMath.MinZoom, camera.Zoom);
        AssertPoint(300, 200, camera.ScreenToWorld(anchor));
    }

    [Fact]
    public void SetZoomKeepsTheViewportCentre()
    {
        var camera = NewCamera();
        camera.Set(1, new GeoPoint(-37, 12));
        var center = camera.CenterWorld;

        camera.SetZoom(2.5);

        Assert.Equal(2.5, camera.Zoom);
        AssertPoint(center, camera.CenterWorld);
    }

    [Fact]
    public void FitZoomKeepsPaddingAndNeverZoomsPastOneAndAHalf()
    {
        var bounds = new GeoRect(0, 0, 1000, 500);

        Assert.Equal(1, CameraMath.FitZoom(bounds, 1192, 692), 9);
        Assert.Equal(1.5, CameraMath.FitZoom(bounds, 5000, 5000));
        Assert.Equal(CameraMath.MinZoom, CameraMath.FitZoom(bounds, 100, 100));
    }

    [Fact]
    public void AnimatedZoomConvergesWhileKeepingTheAnchorFixed()
    {
        var camera = NewCamera();
        var animator = new CameraAnimator(camera);
        var anchor = new GeoPoint(400, 300);

        animator.ZoomAt(anchor, 2);
        animator.Step(Frame);
        Assert.InRange(camera.Zoom, 1.01, 1.99);
        AssertPoint(anchor, camera.ScreenToWorld(anchor));

        RunToEnd(animator);
        Assert.Equal(2, camera.Zoom);
        AssertPoint(anchor, camera.ScreenToWorld(anchor));
        Assert.Null(animator.Kind);
    }

    [Fact]
    public void ZoomEasingIsFrameRateIndependent()
    {
        var slow = NewCamera();
        var fast = NewCamera();
        var slowAnimator = new CameraAnimator(slow);
        var fastAnimator = new CameraAnimator(fast);
        slowAnimator.ZoomAt(new GeoPoint(100, 100), 3);
        fastAnimator.ZoomAt(new GeoPoint(100, 100), 3);

        StepRepeatedly(slowAnimator, Frame, 6);
        StepRepeatedly(fastAnimator, Frame / 2, 12);

        Assert.Equal(slow.Zoom, fast.Zoom, 12);
        AssertPoint(slow.Offset, fast.Offset);
        Assert.Equal(Math.Log(3) * Math.Pow(.78, 6), Math.Log(3) - Math.Log(slow.Zoom), 9);
    }

    [Fact]
    public void RepeatedZoomCompoundsOnTheRunningTarget()
    {
        var camera = NewCamera();
        var animator = new CameraAnimator(camera);

        animator.ZoomAt(new GeoPoint(400, 300), 2);
        animator.Step(Frame);
        animator.ZoomAt(new GeoPoint(400, 300), 1.5);
        RunToEnd(animator);

        Assert.Equal(3, camera.Zoom, 12);
    }

    [Fact]
    public void FitTweenEasesOutCubicAndLandsExactly()
    {
        var camera = NewCamera();
        var animator = new CameraAnimator(camera);

        animator.FitTo(new GeoRect(1000, 1000, 400, 200), CameraMath.FitDurationMs);
        Assert.Equal(CameraAnimationKind.Tween, animator.Kind);
        animator.Step(CameraMath.FitDurationMs / 2);

        Assert.Equal(Math.Pow(1.5, .875), camera.Zoom, 9);
        AssertPoint(1100, 1000, camera.CenterWorld);

        Assert.False(animator.Step(CameraMath.FitDurationMs / 2));
        Assert.Equal(1.5, camera.Zoom, 12);
        AssertPoint(1200, 1100, camera.CenterWorld);
    }

    [Fact]
    public void FitToNothingReturnsToTheOriginAtFullSize()
    {
        var camera = NewCamera();
        camera.Set(3, new GeoPoint(-500, 20));
        var animator = new CameraAnimator(camera);

        animator.FitTo(null, 0);
        animator.Step(1);

        Assert.Equal(1, camera.Zoom, 12);
        AssertPoint(0, 0, camera.CenterWorld);
    }

    [Fact]
    public void InertiaNeedsAFlingAndStopsByItself()
    {
        var camera = NewCamera();
        var animator = new CameraAnimator(camera);

        Assert.False(animator.StartInertia(new GeoPoint(.1, 0)));
        Assert.False(animator.IsRunning);
        Assert.True(animator.StartInertia(new GeoPoint(1, .5)));
        Assert.Equal(CameraAnimationKind.Inertia, animator.Kind);

        RunToEnd(animator);
        Assert.True(camera.Offset.X > 100);
        Assert.Equal(camera.Offset.X / 2, camera.Offset.Y, 9);
    }

    [Fact]
    public void InertiaDistanceIsFrameRateIndependent()
    {
        var slow = NewCamera();
        var fast = NewCamera();
        var slowAnimator = new CameraAnimator(slow);
        var fastAnimator = new CameraAnimator(fast);
        slowAnimator.StartInertia(new GeoPoint(2, -1));
        fastAnimator.StartInertia(new GeoPoint(2, -1));

        StepRepeatedly(slowAnimator, Frame, 10);
        StepRepeatedly(fastAnimator, Frame / 2, 20);

        AssertPoint(slow.Offset, fast.Offset);
    }

    [Fact]
    public void LongFramesAreCappedSoAnimationsNeverJump()
    {
        var capped = NewCamera();
        var reference = NewCamera();
        var cappedAnimator = new CameraAnimator(capped);
        var referenceAnimator = new CameraAnimator(reference);
        cappedAnimator.StartInertia(new GeoPoint(2, 0));
        referenceAnimator.StartInertia(new GeoPoint(2, 0));

        cappedAnimator.Step(500);
        referenceAnimator.Step(48);

        AssertPoint(reference.Offset, capped.Offset);
    }

    [Theory]
    [InlineData(1, 20)]
    [InlineData(.5, 50)]
    [InlineData(4, 40)]
    [InlineData(.1, 50)]
    public void DotSpacingStaysReadable(double zoom, double expected)
    {
        Assert.Equal(expected, CameraMath.DotSpacing(zoom), 9);
    }

    [Fact]
    public void ZoomSliderIsLogarithmic()
    {
        Assert.Equal(0, CameraMath.ZoomToSlider(CameraMath.MinZoom), 9);
        Assert.Equal(CameraMath.SliderRange, CameraMath.ZoomToSlider(CameraMath.MaxZoom), 9);
        Assert.Equal(1.3, CameraMath.SliderToZoom(CameraMath.ZoomToSlider(1.3)), 9);
    }

    [Fact]
    public void WheelZoomIsFasterPerPixelForSmallDeltas()
    {
        Assert.Equal(Math.Exp(.25), CameraMath.WheelZoomFactor(-100), 12);
        Assert.Equal(Math.Exp(-.1), CameraMath.WheelZoomFactor(10), 12);
    }

    [Fact]
    public void PanTrackerSmoothsVelocityAndForgetsStaleReleases()
    {
        var tracker = new CameraPanTracker();
        tracker.Begin(0);

        tracker.Track(new GeoPoint(10, 0), 10);
        tracker.Track(new GeoPoint(10, 0), 20);

        AssertPoint(.75, 0, tracker.ReleaseVelocity(50));
        AssertPoint(0, 0, tracker.ReleaseVelocity(200));
    }

    private static CameraState NewCamera()
    {
        var camera = new CameraState();
        camera.SetViewportSize(800, 600);
        return camera;
    }

    private static void RunToEnd(CameraAnimator animator)
    {
        var frames = 0;
        while (animator.Step(Frame))
        {
            frames++;
            Assert.True(frames < SafetyFrames, "The animation never finished.");
        }

        Assert.False(animator.IsRunning);
    }

    private static void StepRepeatedly(CameraAnimator animator, double frameMs, int count)
    {
        for (var i = 0; i < count; i++)
        {
            animator.Step(frameMs);
        }
    }
}
