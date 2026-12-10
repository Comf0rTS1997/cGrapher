using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Canvas;

/// <summary>Floating tool bar along the bottom edge of the canvas.</summary>
public sealed partial class CanvasToolbox : UserControl
{
    public CanvasToolbox()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the tool groups; set it before the toolbox loads.</summary>
    public CanvasToolboxViewModel? ViewModel { get; set; }

    /// <summary>Lifts the palette and casts its shadow onto the canvas surface.</summary>
    public void CastShadowOn(UIElement receiver) => CanvasSurfaceChrome.CastShadow(Surface, receiver);
}
