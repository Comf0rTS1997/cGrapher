using System.Windows.Input;
using CGrapher.App.Shell;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Canvas;

/// <summary>Shape picker for a wire dropped on empty canvas: the eight shapes plus "No shape".</summary>
public sealed class CanvasShapePickerViewModel
{
    public CanvasShapePickerViewModel(Action<DiagramNodeKind> chooseShape, Action chooseLooseEnd)
    {
        Shapes = DiagramNodeKinds.Shapes.Select(kind => CreateItem(kind, chooseShape)).ToArray();
        NoShapeCommand = new RelayCommand(chooseLooseEnd);
    }

    public IReadOnlyList<CanvasShapePickerItem> Shapes { get; }

    public ICommand NoShapeCommand { get; }

    private static CanvasShapePickerItem CreateItem(DiagramNodeKind kind, Action<DiagramNodeKind> chooseShape)
    {
        var tool = EditorTools.Get(EditorTools.ForNodeKind(kind));
        return new CanvasShapePickerItem(tool.DisplayName, tool.ShortcutKey.ToString(), ShellToolIcons.For(tool.Tool), new RelayCommand(() => chooseShape(kind)));
    }
}
