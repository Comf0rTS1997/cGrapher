using CGrapher.Core.Palette;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Properties;

/// <summary>Right-hand properties pane; resolve it from DI and place it in the shell's pane host.</summary>
public sealed partial class PropertiesPane : UserControl
{
    public PropertiesPane(PropertiesViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ViewModel = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
        ActualThemeChanged += OnActualThemeChanged;
    }

    public PropertiesViewModel ViewModel { get; }

    private static PaletteTheme ToPaletteTheme(ElementTheme theme) => theme == ElementTheme.Dark ? PaletteTheme.Dark : PaletteTheme.Light;

    // Swatch colours follow the theme the pane actually renders in, whatever set it.
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        ViewModel.Theme = ToPaletteTheme(ActualTheme);
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        ViewModel.Theme = ToPaletteTheme(ActualTheme);
    }
}
