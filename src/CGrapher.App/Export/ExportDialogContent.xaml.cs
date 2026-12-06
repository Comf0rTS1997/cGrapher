using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Export;

/// <summary>Content of the export dialog: the format list, the preview with its estimate, and the options of the chosen format.</summary>
public sealed partial class ExportDialogContent : UserControl
{
    private const string MaxWidthKey = "ExportDialogMaxWidth";
    private const string MaxHeightKey = "ExportDialogMaxHeight";
    private const double DefaultRasterizationScale = 1;

    public ExportDialogContent(ExportDialogViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ExportDialogViewModel ViewModel { get; }

    /// <summary>Gets the widest the hosting dialog may grow, which is more than ContentDialog's default.</summary>
    public double DialogMaxWidth => (double)Resources[MaxWidthKey];

    /// <summary>Gets the tallest the hosting dialog may grow.</summary>
    public double DialogMaxHeight => (double)Resources[MaxHeightKey];

    private void OnPreviewAreaSizeChanged(object sender, SizeChangedEventArgs args)
    {
        var scale = XamlRoot?.RasterizationScale ?? DefaultRasterizationScale;
        ViewModel.SetPreviewArea(args.NewSize.Width, args.NewSize.Height, scale);
    }
}
