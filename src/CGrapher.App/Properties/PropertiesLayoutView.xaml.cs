using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>X, Y, W and H number boxes in a two-by-two grid.</summary>
public sealed partial class PropertiesLayoutView : UserControl
{
    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(Layout),
        typeof(PropertiesLayoutViewModel),
        typeof(PropertiesLayoutView),
        new PropertyMetadata(null));

    public PropertiesLayoutView()
    {
        InitializeComponent();
    }

    public PropertiesLayoutViewModel? Layout
    {
        get => (PropertiesLayoutViewModel?)GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }
}
