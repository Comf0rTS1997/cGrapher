using CGrapher.App.Common;
using CGrapher.Core.Model;
using Microsoft.UI.Xaml;

namespace CGrapher.App.Properties;

/// <summary>Looks up the stroke icon of a node kind among the app's CgIcon resources, for x:Bind function bindings.</summary>
public static class PropertiesIcons
{
    public static StrokeIconData ForKind(DiagramNodeKind kind)
    {
        var key = kind switch
        {
            DiagramNodeKind.Rectangle => "CgIconRect",
            DiagramNodeKind.RoundedRectangle => "CgIconRounded",
            DiagramNodeKind.Ellipse => "CgIconEllipse",
            DiagramNodeKind.Diamond => "CgIconDiamond",
            DiagramNodeKind.Hexagon => "CgIconHexagon",
            DiagramNodeKind.Parallelogram => "CgIconParallelogram",
            DiagramNodeKind.Cylinder => "CgIconCylinder",
            DiagramNodeKind.Text => "CgIconText",
            DiagramNodeKind.Section => "CgIconSection",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown node kind."),
        };

        return (StrokeIconData)Application.Current.Resources[key];
    }
}
