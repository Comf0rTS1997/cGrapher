using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>Pane view with nothing selected: canvas settings.</summary>
public sealed partial class PropertiesCanvasView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(PropertiesCanvasViewModel),
        typeof(PropertiesCanvasView),
        new PropertyMetadata(null));

    public PropertiesCanvasView()
    {
        InitializeComponent();
    }

    public PropertiesCanvasViewModel? ViewModel
    {
        get => (PropertiesCanvasViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
}
