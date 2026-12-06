using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace CGrapher.App.Common;

/// <summary>Draws a 20x20 view-box stroke icon in the current Foreground, scaled to the control size.</summary>
[TemplatePart(Name = DashedPathPartName, Type = typeof(Path))]
[TemplatePart(Name = FillPathPartName, Type = typeof(Path))]
[TemplatePart(Name = StrokePathPartName, Type = typeof(Path))]
public sealed class StrokeIcon : Control
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data),
        typeof(StrokeIconData),
        typeof(StrokeIcon),
        new PropertyMetadata(null, OnAppearanceChanged));

    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness),
        typeof(double),
        typeof(StrokeIcon),
        new PropertyMetadata(DefaultStrokeThickness, OnAppearanceChanged));

    private const string DashedPathPartName = "PART_DashedPath";
    private const string FillPathPartName = "PART_FillPath";
    private const string StrokePathPartName = "PART_StrokePath";
    private const double DefaultStrokeThickness = 1.4;
    private const double OpaqueFill = 1.0;
    private static readonly char[] dashSeparators = [' ', ','];

    private readonly List<ForegroundWatch> ancestorWatches = [];
    private Path? dashedPath;
    private Path? fillPath;
    private Path? strokePath;
    private bool foregroundRefreshQueued;

    public StrokeIcon()
    {
        DefaultStyleKey = typeof(StrokeIcon);
        RegisterPropertyChangedCallback(ForegroundProperty, OnOwnForegroundChanged);
        ActualThemeChanged += OnActualThemeChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets or sets the icon to draw, usually a CgIcon* resource.</summary>
    public StrokeIconData? Data
    {
        get => (StrokeIconData?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>Gets or sets the stroke width in view-box units.</summary>
    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        dashedPath = GetRequiredPart(DashedPathPartName);
        fillPath = GetRequiredPart(FillPathPartName);
        strokePath = GetRequiredPart(StrokePathPartName);
        UpdatePaths();
        ApplyForeground();
    }

    private static void OnAppearanceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((StrokeIcon)sender).UpdatePaths();
    }

    private static Geometry? ToGeometry(string? pathData)
    {
        if (string.IsNullOrWhiteSpace(pathData))
        {
            return null;
        }

        return (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), pathData);
    }

    private static DoubleCollection ToDashArray(string? dashPattern, double strokeThickness)
    {
        // XAML dash lengths are multiples of the stroke thickness, SVG ones are absolute.
        var dashArray = new DoubleCollection();
        if (string.IsNullOrWhiteSpace(dashPattern))
        {
            return dashArray;
        }

        foreach (var part in dashPattern.Split(dashSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            dashArray.Add(double.Parse(part, CultureInfo.InvariantCulture) / strokeThickness);
        }

        return dashArray;
    }

    private static DependencyProperty? ForegroundPropertyOf(DependencyObject element) => element switch
    {
        Control => ForegroundProperty,
        ContentPresenter => ContentPresenter.ForegroundProperty,
        _ => null,
    };

    private Path GetRequiredPart(string name)
    {
        return GetTemplateChild(name) as Path
            ?? throw new InvalidOperationException($"{nameof(StrokeIcon)} template is missing the Path part '{name}'.");
    }

    private void UpdatePaths()
    {
        if (dashedPath is null || fillPath is null || strokePath is null)
        {
            return;
        }

        var data = Data;
        strokePath.Data = ToGeometry(data?.Stroke);
        dashedPath.Data = ToGeometry(data?.DashedStroke);
        dashedPath.StrokeDashArray = ToDashArray(data?.DashPattern, StrokeThickness);
        fillPath.Data = ToGeometry(data?.Fill);
        fillPath.Opacity = data?.FillOpacity ?? OpaqueFill;
    }

    private void ApplyForeground()
    {
        if (dashedPath is null || fillPath is null || strokePath is null)
        {
            return;
        }

        var brush = Foreground;
        strokePath.Stroke = brush;
        dashedPath.Stroke = brush;
        fillPath.Fill = brush;
    }

    private void OnOwnForegroundChanged(DependencyObject sender, DependencyProperty property)
    {
        ApplyForeground();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        QueueForegroundRefresh();
    }

    // Inherited Foreground changes raise no notification here, so the icon watches the ancestors whose Foreground states set.
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        WatchAncestors();
        ApplyForeground();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        // A move in the tree can raise the new Loaded before the old Unloaded.
        if (IsLoaded)
        {
            return;
        }

        UnwatchAncestors();
    }

    private void WatchAncestors()
    {
        UnwatchAncestors();
        for (var current = VisualTreeHelper.GetParent(this); current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ForegroundPropertyOf(current) is not { } property)
            {
                continue;
            }

            var token = current.RegisterPropertyChangedCallback(property, OnAncestorForegroundChanged);
            ancestorWatches.Add(new ForegroundWatch(current, property, token));
        }
    }

    private void UnwatchAncestors()
    {
        foreach (var watch in ancestorWatches)
        {
            watch.Owner.UnregisterPropertyChangedCallback(watch.Property, watch.Token);
        }

        ancestorWatches.Clear();
    }

    private void OnAncestorForegroundChanged(DependencyObject sender, DependencyProperty property)
    {
        QueueForegroundRefresh();
    }

    // The inherited value is read once the ancestor's change has settled, which also coalesces bursts of state changes.
    private void QueueForegroundRefresh()
    {
        if (foregroundRefreshQueued)
        {
            return;
        }

        foregroundRefreshQueued = DispatcherQueue.TryEnqueue(() =>
        {
            foregroundRefreshQueued = false;
            ApplyForeground();
        });
    }

    private readonly record struct ForegroundWatch(DependencyObject Owner, DependencyProperty Property, long Token);
}
