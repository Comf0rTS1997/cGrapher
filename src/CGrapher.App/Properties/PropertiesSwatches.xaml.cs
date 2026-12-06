using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>Wrapping colour swatch row with the custom colour picker flyout behind its trailing "+".</summary>
public sealed partial class PropertiesSwatches : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row),
        typeof(PropertiesSwatchRowViewModel),
        typeof(PropertiesSwatches),
        new PropertyMetadata(null));

    public PropertiesSwatches()
    {
        InitializeComponent();
    }

    public PropertiesSwatchRowViewModel? Row
    {
        get => (PropertiesSwatchRowViewModel?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }

    private void OnAddSwatchClick(object sender, RoutedEventArgs args)
    {
        CustomColorFlyout.ShowAt((FrameworkElement)sender);
    }

    private void OnCustomColorFlyoutOpening(object? sender, object args)
    {
        CustomColorPicker.Color = RequireRow().PickerColor;
    }

    private void OnAddCustomColorClick(object sender, RoutedEventArgs args)
    {
        var color = CustomColorPicker.Color;
        CustomColorFlyout.Hide();
        RequireRow().AddCustomColor(color);
    }

    private void OnCancelCustomColorClick(object sender, RoutedEventArgs args)
    {
        CustomColorFlyout.Hide();
    }

    private PropertiesSwatchRowViewModel RequireRow() =>
        Row ?? throw new InvalidOperationException($"{nameof(PropertiesSwatches)} needs a {nameof(Row)} before it can pick colours.");
}
