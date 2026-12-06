using CGrapher.App.Common;
using CGrapher.App.Shell;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Canvas;

/// <summary>One toolbox button: the tool's icon, name and shortcut, checked while the tool is active.</summary>
public sealed partial class CanvasToolItemViewModel : ObservableObject
{
    private readonly CanvasViewState viewState;

    public CanvasToolItemViewModel(EditorTool tool, CanvasViewState viewState)
    {
        this.viewState = viewState;
        var info = EditorTools.Get(tool);
        Tool = tool;
        Name = info.DisplayName;
        Shortcut = info.ShortcutKey.ToString();
        Icon = ShellToolIcons.For(tool);
    }

    public EditorTool Tool { get; }

    public string Name { get; }

    public string Shortcut { get; }

    public StrokeIconData Icon { get; }

    /// <summary>Checking the button activates the tool; unchecking is ignored because another tool's check replaces it.</summary>
    public bool IsActive
    {
        get => viewState.ActiveTool == Tool;
        set
        {
            if (value)
            {
                viewState.ActiveTool = Tool;
            }
        }
    }

    /// <summary>Tells the view the active tool changed.</summary>
    public void Refresh() => OnPropertyChanged(nameof(IsActive));
}
