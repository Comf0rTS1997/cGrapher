using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>Hosts the bottom canvas overlays, the toolbox and the minimap, and lays them out with <see cref="CanvasToolboxDockLayout"/>.</summary>
public sealed class CanvasToolboxDock : Panel
{
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing),
        typeof(double),
        typeof(CanvasToolboxDock),
        new PropertyMetadata(NoSpacing, OnSpacingChanged));

    private const double NoSpacing = 0;

    /// <summary>Gets or sets the gap the toolbox keeps to the minimap.</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (toolbox, minimap) = Overlays();
        toolbox.Measure(availableSize);
        minimap.Measure(availableSize);
        return new Size(
            Math.Max(toolbox.DesiredSize.Width, minimap.DesiredSize.Width),
            toolbox.DesiredSize.Height + Spacing + minimap.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (toolbox, minimap) = Overlays();
        var toolboxSize = toolbox.DesiredSize;
        var minimapSize = minimap.DesiredSize;
        var (toolboxAt, minimapAt) = CanvasToolboxDockLayout.Arrange(
            (finalSize.Width, finalSize.Height),
            (toolboxSize.Width, toolboxSize.Height),
            (minimapSize.Width, minimapSize.Height),
            Spacing);
        toolbox.Arrange(new Rect(new Point(toolboxAt.X, toolboxAt.Y), toolboxSize));
        minimap.Arrange(new Rect(new Point(minimapAt.X, minimapAt.Y), minimapSize));
        return finalSize;
    }

    private static void OnSpacingChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((CanvasToolboxDock)sender).InvalidateMeasure();
    }

    private (CanvasToolbox Toolbox, CanvasMinimap Minimap) Overlays() =>
        (Children.OfType<CanvasToolbox>().Single(), Children.OfType<CanvasMinimap>().Single());
}
