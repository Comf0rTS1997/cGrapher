using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace CGrapher.App.Canvas;

/// <summary>Fades a floating surface in or out while sliding it by a few pixels, like the design's CSS transitions.</summary>
internal sealed class CanvasSurfaceTransition
{
    private const double Shown = 1;
    private const double Hidden = 0;
    private const double Rest = 0;
    private const string OpacityPath = "Opacity";
    private const string OffsetPath = "Y";

    private readonly UIElement target;
    private readonly TranslateTransform translate;
    private readonly double hiddenOffset;
    private readonly Storyboard storyboard = new();
    private readonly DoubleAnimation opacity;
    private readonly DoubleAnimation offset;

    /// <summary>The hidden surface sits hiddenOffset pixels below (positive) or above (negative) its resting place.</summary>
    public CanvasSurfaceTransition(UIElement target, TranslateTransform translate, TimeSpan duration, double hiddenOffset)
    {
        this.target = target;
        this.translate = translate;
        this.hiddenOffset = hiddenOffset;
        opacity = CreateAnimation(duration, target, OpacityPath);
        offset = CreateAnimation(duration, translate, OffsetPath);
        storyboard.Children.Add(opacity);
        storyboard.Children.Add(offset);
    }

    public void Show(bool animate) => Run(Shown, Rest, animate);

    public void Hide(bool animate) => Run(Hidden, hiddenOffset, animate);

    private static DoubleAnimation CreateAnimation(TimeSpan duration, DependencyObject animated, string property)
    {
        var animation = new DoubleAnimation
        {
            Duration = new Duration(duration),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };

        Storyboard.SetTarget(animation, animated);
        Storyboard.SetTargetProperty(animation, property);
        return animation;
    }

    private void Run(double targetOpacity, double targetOffset, bool animate)
    {
        // Stopping drops the animated values, so keep the current look as the start of the next run.
        var currentOpacity = target.Opacity;
        var currentOffset = translate.Y;
        storyboard.Stop();
        target.Opacity = animate ? currentOpacity : targetOpacity;
        translate.Y = animate ? currentOffset : targetOffset;
        if (!animate)
        {
            return;
        }

        opacity.To = targetOpacity;
        offset.To = targetOffset;
        storyboard.Begin();
    }
}
