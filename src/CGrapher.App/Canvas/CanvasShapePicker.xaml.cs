using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Canvas;

/// <summary>Content of the "Add shape" flyout shown when a new wire is dropped on empty canvas.</summary>
public sealed partial class CanvasShapePicker : UserControl
{
    public CanvasShapePicker()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the picker choices; set it before the flyout first opens.</summary>
    public CanvasShapePickerViewModel? ViewModel { get; set; }
}
