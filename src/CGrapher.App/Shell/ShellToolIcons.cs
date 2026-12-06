using CGrapher.App.Common;
using CGrapher.Core.Settings;
using Microsoft.UI.Xaml;

namespace CGrapher.App.Shell;

/// <summary>Maps each canvas tool to its CgIcon* stroke icon resource.</summary>
public static class ShellToolIcons
{
    private static readonly Dictionary<EditorTool, string> resourceKeys = new()
    {
        [EditorTool.Select] = "CgIconSelect",
        [EditorTool.Pan] = "CgIconPan",
        [EditorTool.Section] = "CgIconSection",
        [EditorTool.Wire] = "CgIconWire",
        [EditorTool.Rectangle] = "CgIconRect",
        [EditorTool.RoundedRectangle] = "CgIconRounded",
        [EditorTool.Ellipse] = "CgIconEllipse",
        [EditorTool.Diamond] = "CgIconDiamond",
        [EditorTool.Hexagon] = "CgIconHexagon",
        [EditorTool.Parallelogram] = "CgIconParallelogram",
        [EditorTool.Cylinder] = "CgIconCylinder",
        [EditorTool.Text] = "CgIconText",
    };

    /// <summary>Returns the icon drawn for the tool in the toolbox and status bar.</summary>
    public static StrokeIconData For(EditorTool tool)
    {
        if (!resourceKeys.TryGetValue(tool, out var key))
        {
            throw new ArgumentOutOfRangeException(nameof(tool), tool, "The tool has no icon.");
        }

        return (StrokeIconData)Application.Current.Resources[key];
    }
}
