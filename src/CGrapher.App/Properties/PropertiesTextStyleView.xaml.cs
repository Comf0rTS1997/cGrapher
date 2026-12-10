using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>Font family and size boxes, bold/italic/underline toggles and the font colour swatches.</summary>
public sealed partial class PropertiesTextStyleView : UserControl
{
    public static readonly DependencyProperty TextStyleProperty = DependencyProperty.Register(
        nameof(TextStyle),
        typeof(PropertiesTextStyleViewModel),
        typeof(PropertiesTextStyleView),
        new PropertyMetadata(null));

    public PropertiesTextStyleView()
    {
        InitializeComponent();
    }

    public PropertiesTextStyleViewModel? TextStyle
    {
        get => (PropertiesTextStyleViewModel?)GetValue(TextStyleProperty);
        set => SetValue(TextStyleProperty, value);
    }
}
