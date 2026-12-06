using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>Picks the swatch, automatic or add template for an entry of a swatch row.</summary>
public sealed partial class PropertiesSwatchTemplateSelector : DataTemplateSelector
{
    public DataTemplate? ColorTemplate { get; set; }

    public DataTemplate? AutomaticTemplate { get; set; }

    public DataTemplate? AddTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
    {
        var swatch = item as PropertiesSwatchViewModel
            ?? throw new ArgumentException($"Swatch rows only hold {nameof(PropertiesSwatchViewModel)} items.", nameof(item));
        var template = swatch.Kind switch
        {
            PropertiesSwatchKind.Color => ColorTemplate,
            PropertiesSwatchKind.Automatic => AutomaticTemplate,
            PropertiesSwatchKind.Add => AddTemplate,
            _ => throw new ArgumentOutOfRangeException(nameof(item), swatch.Kind, "Unknown swatch kind."),
        };

        return template ?? throw new InvalidOperationException($"No template is set for {swatch.Kind} swatches.");
    }

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}
