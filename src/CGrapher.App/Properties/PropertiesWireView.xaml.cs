using CGrapher.Core.Model;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace CGrapher.App.Properties;

/// <summary>Pane view for one selected wire.</summary>
public sealed partial class PropertiesWireView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(PropertiesWireViewModel),
        typeof(PropertiesWireView),
        new PropertyMetadata(null));

    public PropertiesWireView()
    {
        InitializeComponent();

        // Set before bindings run, so a range coercion never writes a clamped width back into the wire.
        LineWidthSlider.Minimum = DiagramWire.MinWidth;
        LineWidthSlider.Maximum = DiagramWire.MaxWidth;
        LineWidthSlider.StepFrequency = DiagramWire.WidthStep;
    }

    public PropertiesWireViewModel? ViewModel
    {
        get => (PropertiesWireViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private void OnLabelKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Enter)
        {
            return;
        }

        args.Handled = true;
        ViewModel?.Label.EndEdit();
    }
}
