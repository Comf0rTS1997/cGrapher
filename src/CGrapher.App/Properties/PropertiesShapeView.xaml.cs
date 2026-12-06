using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>Pane view for one selected shape.</summary>
public sealed partial class PropertiesShapeView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(PropertiesShapeViewModel),
        typeof(PropertiesShapeView),
        new PropertyMetadata(null));

    public PropertiesShapeView()
    {
        InitializeComponent();
    }

    public PropertiesShapeViewModel? ViewModel
    {
        get => (PropertiesShapeViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    // The file picker needs the hosting window, which only the view knows.
    private void OnAddImageClick(object sender, RoutedEventArgs args)
    {
        ViewModel?.AddImageCommand.Execute(XamlRoot);
    }
}
