using System.ComponentModel;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;

namespace CGrapher.App.Canvas;

/// <summary>Toolbox groups in the design's order: select and pan, section, the eight shapes, wire.</summary>
public sealed class CanvasToolboxViewModel
{
    private readonly CanvasViewState viewState;
    private readonly CanvasToolItemViewModel[] all;

    public CanvasToolboxViewModel(CanvasViewState viewState)
    {
        this.viewState = viewState;
        NavigationTools = Create(EditorTool.Select, EditorTool.Pan);
        SectionTools = Create(EditorTool.Section);
        ShapeTools = Create(DiagramNodeKinds.Shapes.Select(EditorTools.ForNodeKind).ToArray());
        WireTools = Create(EditorTool.Wire);
        all = [.. NavigationTools, .. SectionTools, .. ShapeTools, .. WireTools];
        viewState.PropertyChanged += OnViewStateChanged;
    }

    public IReadOnlyList<CanvasToolItemViewModel> NavigationTools { get; }

    public IReadOnlyList<CanvasToolItemViewModel> SectionTools { get; }

    public IReadOnlyList<CanvasToolItemViewModel> ShapeTools { get; }

    public IReadOnlyList<CanvasToolItemViewModel> WireTools { get; }

    private CanvasToolItemViewModel[] Create(params EditorTool[] tools) =>
        tools.Select(tool => new CanvasToolItemViewModel(tool, viewState)).ToArray();

    private void OnViewStateChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(CanvasViewState.ActiveTool))
        {
            return;
        }

        foreach (var item in all)
        {
            item.Refresh();
        }
    }
}
