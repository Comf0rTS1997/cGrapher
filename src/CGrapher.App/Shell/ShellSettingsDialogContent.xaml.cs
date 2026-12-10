using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Shell;

/// <summary>Body of the Settings dialog: app theme, mouse wheel behaviour and the default font.</summary>
public sealed partial class ShellSettingsDialogContent : UserControl
{
    public ShellSettingsDialogContent(ShellSettingsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ShellSettingsViewModel ViewModel { get; }
}
