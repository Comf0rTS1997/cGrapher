using CGrapher.Core.Geometry;

namespace CGrapher.Core.Camera;

/// <summary>Frame-rate-independent camera animations; the UI calls <see cref="Step"/> once per rendered frame.</summary>
public sealed class CameraAnimator
{
    /// <summary>Fraction of the remaining log-zoom distance covered per reference frame.</summary>
    public const double ZoomEaseRate = .22;

    /// <summary>Frame length the easing and decay rates are expressed in.</summary>
    public const double ReferenceFrameMs = 16.7;

    /// <summary>Pan velocity multiplier per reference frame while coasting.</summary>
    public const double InertiaDecay = .94;

    /// <summary>Release speed in screen pixels per millisecond below which no inertia starts.</summary>
    public const double InertiaStartSpeed = .15;

    /// <summary>Speed in screen pixels per millisecond at which coasting stops.</summary>
    public const double InertiaStopSpeed = .02;

    private const double MinFrameMs = 1;
    private const double MaxFrameMs = 48;
    private const double ZoomSettleLogDelta = .001;
    private const double DefaultZoom = 1;
    private const double EaseOutPower = 3;

    private readonly CameraState camera;
    private Animation? current;

    public CameraAnimator(CameraState camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        this.camera = camera;
    }

    public bool IsRunning => current is not null;

    public CameraAnimationKind? Kind => current?.Kind;

    /// <summary>Eases zoom by a factor around a screen anchor; repeated calls compound on the running target.</summary>
    public void ZoomAt(GeoPoint screenAnchor, double factor)
    {
        var baseZoom = current is ZoomAnimation running ? running.Target : camera.Zoom;
        current = new ZoomAnimation(CameraMath.ClampZoom(baseZoom * factor), screenAnchor, camera.ScreenToWorld(screenAnchor));
    }

    /// <summary>One zoom step around the viewport centre.</summary>
    public void ZoomStep(bool zoomIn) => ZoomAt(camera.ViewportCenter, zoomIn ? CameraMath.ZoomStepFactor : 1 / CameraMath.ZoomStepFactor);

    /// <summary>Ease-out cubic move to a zoom (clamped) and world centre, interpolating zoom logarithmically.</summary>
    public void AnimateTo(double zoom, GeoPoint worldCenter, double durationMs)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(durationMs);
        current = new TweenAnimation(camera.Zoom, camera.CenterWorld, CameraMath.ClampZoom(zoom), worldCenter, durationMs);
    }

    /// <summary>Fits the bounds into the viewport; null bounds return to 100 % at the origin.</summary>
    public void FitTo(GeoRect? bounds, double durationMs)
    {
        if (bounds is not { } box)
        {
            AnimateTo(DefaultZoom, default, durationMs);
            return;
        }

        AnimateTo(CameraMath.FitZoom(box, camera.ViewportWidth, camera.ViewportHeight), box.Center, durationMs);
    }

    /// <summary>Animates back to 100 % around the current centre.</summary>
    public void ResetZoom() => AnimateTo(DefaultZoom, camera.CenterWorld, CameraMath.ResetZoomDurationMs);

    /// <summary>Starts coasting with a release velocity in screen pixels per millisecond; false when too slow.</summary>
    public bool StartInertia(GeoPoint velocity)
    {
        if (velocity.Length < InertiaStartSpeed)
        {
            return false;
        }

        current = new InertiaAnimation(velocity);
        return true;
    }

    public void Stop() => current = null;

    /// <summary>Advances the running animation by the elapsed time; returns true while it is still running.</summary>
    public bool Step(double elapsedMs)
    {
        if (!double.IsFinite(elapsedMs) || elapsedMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedMs), elapsedMs, "Elapsed time must be a non-negative finite number.");
        }

        if (current is not null && current.Step(camera, elapsedMs))
        {
            current = null;
        }

        return current is not null;
    }

    // Long frames (a stalled UI thread) are capped so easing and coasting never jump.
    private static double FrameMs(double elapsedMs) => Math.Clamp(elapsedMs, MinFrameMs, MaxFrameMs);

    private abstract class Animation
    {
        public abstract CameraAnimationKind Kind { get; }

        /// <summary>Applies one frame and returns true when the animation has finished.</summary>
        public abstract bool Step(CameraState camera, double elapsedMs);
    }

    private sealed class ZoomAnimation(double target, GeoPoint screenAnchor, GeoPoint worldAnchor) : Animation
    {
        public double Target => target;

        public override CameraAnimationKind Kind => CameraAnimationKind.Zoom;

        public override bool Step(CameraState camera, double elapsedMs)
        {
            var currentLog = Math.Log(camera.Zoom);
            var targetLog = Math.Log(target);
            var fraction = 1 - Math.Pow(1 - ZoomEaseRate, FrameMs(elapsedMs) / ReferenceFrameMs);
            var done = Math.Abs(targetLog - currentLog) < ZoomSettleLogDelta;
            var zoom = done ? target : Math.Exp(currentLog + ((targetLog - currentLog) * fraction));
            camera.Set(zoom, screenAnchor - (worldAnchor * zoom));
            return done;
        }
    }

    private sealed class TweenAnimation(double startZoom, GeoPoint startCenter, double endZoom, GeoPoint endCenter, double durationMs) : Animation
    {
        private double elapsed;

        public override CameraAnimationKind Kind => CameraAnimationKind.Tween;

        public override bool Step(CameraState camera, double elapsedMs)
        {
            elapsed += elapsedMs;
            var progress = durationMs > 0 ? Math.Clamp(elapsed / durationMs, 0, 1) : 1;
            var eased = 1 - Math.Pow(1 - progress, EaseOutPower);
            var zoom = Math.Exp(Math.Log(startZoom) + ((Math.Log(endZoom) - Math.Log(startZoom)) * eased));
            var center = startCenter.Lerp(endCenter, eased);
            camera.Set(zoom, camera.ViewportCenter - (center * zoom));
            return progress >= 1;
        }
    }

    // Integrates the exponential decay exactly, so the coast distance does not depend on the frame rate.
    private sealed class InertiaAnimation(GeoPoint velocity) : Animation
    {
        private static readonly double decayPerMs = -Math.Log(InertiaDecay) / ReferenceFrameMs;

        public override CameraAnimationKind Kind => CameraAnimationKind.Inertia;

        public override bool Step(CameraState camera, double elapsedMs)
        {
            var frame = FrameMs(elapsedMs);
            var retained = Math.Exp(-decayPerMs * frame);
            var travel = velocity * ((1 - retained) / decayPerMs);
            camera.PanBy(travel.X, travel.Y);
            velocity *= retained;
            return velocity.Length < InertiaStopSpeed;
        }
    }
}
