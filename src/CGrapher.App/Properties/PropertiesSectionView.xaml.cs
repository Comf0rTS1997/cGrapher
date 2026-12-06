using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace CGrapher.App.Properties;

/// <summary>Pane view for one selected section.</summary>
public sealed partial class PropertiesSectionView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(PropertiesSectionViewModel),
        typeof(PropertiesSectionView),
        new PropertyMetadata(null));

    public PropertiesSectionView()
    {
        InitializeComponent();
    }

    public PropertiesSectionViewModel? ViewModel
    {
        get => (PropertiesSectionViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private void OnNameKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Enter)
        {
            return;
        }

        args.Handled = true;
        ViewModel?.Name.EndEdit();
    }
}
