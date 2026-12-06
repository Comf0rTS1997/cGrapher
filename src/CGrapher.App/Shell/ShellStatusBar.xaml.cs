using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Shell;

/// <summary>Status bar: active tool, cursor position, selection summary, minimap toggle and zoom controls.</summary>
public sealed partial class ShellStatusBar : UserControl
{
    public ShellStatusBar(ShellStatusBarViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ShellStatusBarViewModel ViewModel { get; }
}
