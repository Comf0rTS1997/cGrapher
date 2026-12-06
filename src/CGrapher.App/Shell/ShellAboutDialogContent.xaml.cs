using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Shell;

/// <summary>Body of the About dialog: logo, name, version, a one-line description and the licence links.</summary>
public sealed partial class ShellAboutDialogContent : UserControl
{
    public ShellAboutDialogContent(ShellAboutViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ShellAboutViewModel ViewModel { get; }
}
