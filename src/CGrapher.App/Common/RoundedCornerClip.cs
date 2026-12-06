using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;

namespace CGrapher.App.Common;

/// <summary>Clips an element's children to its own CornerRadius, which WinUI does not do by itself.</summary>
public static class RoundedCornerClip
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(RoundedCornerClip),
        new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(FrameworkElement element)
    {
        return (bool)element.GetValue(IsEnabledProperty);
    }

    public static void SetIsEnabled(FrameworkElement element, bool value)
    {
        element.SetValue(IsEnabledProperty, value);
    }

    private static void OnIsEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not FrameworkElement element)
        {
            throw new InvalidOperationException($"{nameof(RoundedCornerClip)} only applies to a FrameworkElement.");
        }

        element.SizeChanged -= OnSizeChanged;
        if (!(bool)args.NewValue)
        {
            ElementCompositionPreview.GetElementVisual(element).Clip = null;
            return;
        }

        element.SizeChanged += OnSizeChanged;
        ApplyClip(element);
    }

    private static void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        ApplyClip((FrameworkElement)sender);
    }

    private static void ApplyClip(FrameworkElement element)
    {
        var radius = GetCornerRadius(element);
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.Clip = visual.Compositor.CreateRectangleClip(
            0,
            0,
            (float)element.ActualWidth,
            (float)element.ActualHeight,
            new Vector2((float)radius.TopLeft),
            new Vector2((float)radius.TopRight),
            new Vector2((float)radius.BottomRight),
            new Vector2((float)radius.BottomLeft));
    }

    private static CornerRadius GetCornerRadius(FrameworkElement element)
    {
        return element switch
        {
            Border border => border.CornerRadius,
            Grid grid => grid.CornerRadius,
            Control control => control.CornerRadius,
            ContentPresenter presenter => presenter.CornerRadius,
            _ => throw new NotSupportedException($"{nameof(RoundedCornerClip)} cannot read a corner radius from {element.GetType().Name}."),
        };
    }
}
