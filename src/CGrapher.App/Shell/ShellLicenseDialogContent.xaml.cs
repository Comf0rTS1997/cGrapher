using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Shell;

/// <summary>Body of the licence dialog: the selectable text of the licence or the third-party notices.</summary>
public sealed partial class ShellLicenseDialogContent : UserControl
{
    private const string MaxWidthKey = "ShellLicenseDialogMaxWidth";
    private const string MaxHeightKey = "ShellLicenseDialogMaxHeight";

    public ShellLicenseDialogContent(ShellLicenseViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ShellLicenseViewModel ViewModel { get; }

    /// <summary>Gets the widest the hosting dialog may grow, which is more than ContentDialog's default.</summary>
    public double DialogMaxWidth => (double)Resources[MaxWidthKey];

    /// <summary>Gets the tallest the hosting dialog may grow.</summary>
    public double DialogMaxHeight => (double)Resources[MaxHeightKey];
}
