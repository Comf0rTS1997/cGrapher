using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Properties;

/// <summary>X, Y, W and H boxes of one node, shown rounded; each committed value is applied as one undo step.</summary>
public sealed partial class PropertiesLayoutViewModel : ObservableObject
{
    private readonly DiagramEditor editor;
    private string? nodeId;
    private bool isLoading;

    public PropertiesLayoutViewModel(DiagramEditor editor)
    {
        this.editor = editor;
    }

    [ObservableProperty]
    public partial double X { get; set; }

    [ObservableProperty]
    public partial double Y { get; set; }

    [ObservableProperty]
    public partial double Width { get; set; }

    [ObservableProperty]
    public partial double Height { get; set; }

    public void Load(DiagramNode node)
    {
        nodeId = node.Id;
        isLoading = true;
        try
        {
            X = GeoMath.RoundHalfUp(node.X);
            Y = GeoMath.RoundHalfUp(node.Y);
            Width = GeoMath.RoundHalfUp(node.Width);
            Height = GeoMath.RoundHalfUp(node.Height);
        }
        finally
        {
            isLoading = false;
        }
    }

    partial void OnXChanged(double value) => Apply();

    partial void OnYChanged(double value) => Apply();

    partial void OnWidthChanged(double value) => Apply();

    partial void OnHeightChanged(double value) => Apply();

    // Keeps the exact model value for fields the user did not change, so unrounded positions survive.
    private static double Choose(double shown, double actual) => shown == GeoMath.RoundHalfUp(actual) ? actual : shown;

    private void Apply()
    {
        if (isLoading || nodeId is null || editor.Document.FindNode(nodeId) is not { } node)
        {
            return;
        }

        if (!double.IsFinite(X) || !double.IsFinite(Y) || !double.IsFinite(Width) || !double.IsFinite(Height))
        {
            // A cleared box reads as NaN; show the current geometry again instead of applying it.
            Load(node);
            return;
        }

        var bounds = new GeoRect(Choose(X, node.X), Choose(Y, node.Y), Choose(Width, node.Width), Choose(Height, node.Height));
        if (bounds != node.Bounds)
        {
            editor.SetNodeGeometry(node.Id, bounds);
        }
    }
}
