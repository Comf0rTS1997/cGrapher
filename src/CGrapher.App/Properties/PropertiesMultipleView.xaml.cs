using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>Pane view for a multiple selection.</summary>
public sealed partial class PropertiesMultipleView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(PropertiesMultipleViewModel),
        typeof(PropertiesMultipleView),
        new PropertyMetadata(null));

    public PropertiesMultipleView()
    {
        InitializeComponent();
    }

    public PropertiesMultipleViewModel? ViewModel
    {
        get => (PropertiesMultipleViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
}
