using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Properties;

/// <summary>Root of the properties pane: follows editor and settings changes and loads the view model the selection calls for.</summary>
public sealed partial class PropertiesViewModel : ObservableObject
{
    private readonly DiagramEditor editor;
    private bool isRefreshing;
    private bool refreshAgain;

    public PropertiesViewModel(
        DiagramEditor editor,
        EditorSettings settings,
        PendingEditCoordinator pendingEdits,
        PropertiesCanvasViewModel canvas,
        PropertiesShapeViewModel shape,
        PropertiesSectionViewModel section,
        PropertiesWireViewModel wire,
        PropertiesMultipleViewModel multiple)
    {
        this.editor = editor;
        Canvas = canvas;
        Shape = shape;
        Section = section;
        Wire = wire;
        Multiple = multiple;
        editor.Changed += OnEditorChanged;
        settings.PropertyChanged += OnSettingsChanged;
        pendingEdits.CommitRequested += OnCommitRequested;
        RequestRefresh();
    }

    public PropertiesCanvasViewModel Canvas { get; }

    public PropertiesShapeViewModel Shape { get; }

    public PropertiesSectionViewModel Section { get; }

    public PropertiesWireViewModel Wire { get; }

    public PropertiesMultipleViewModel Multiple { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCanvasVisible), nameof(IsShapeVisible), nameof(IsSectionVisible), nameof(IsWireVisible), nameof(IsMultipleVisible))]
    public partial PropertiesPaneState State { get; private set; }

    /// <summary>Gets or sets the theme swatch colours resolve against; the pane sets it from its actual theme.</summary>
    [ObservableProperty]
    public partial PaletteTheme Theme { get; set; }

    public bool IsCanvasVisible => State == PropertiesPaneState.Canvas;

    public bool IsShapeVisible => State == PropertiesPaneState.Shape;

    public bool IsSectionVisible => State == PropertiesPaneState.Section;

    public bool IsWireVisible => State == PropertiesPaneState.Wire;

    public bool IsMultipleVisible => State == PropertiesPaneState.Multiple;

    private static PropertiesPaneState StateFor(IReadOnlyList<DiagramNode> nodes, IReadOnlyList<DiagramWire> wires) => (nodes.Count, wires.Count) switch
    {
        (0, 0) => PropertiesPaneState.Canvas,
        (1, 0) => nodes[0].IsSection ? PropertiesPaneState.Section : PropertiesPaneState.Shape,
        (0, 1) => PropertiesPaneState.Wire,
        _ => PropertiesPaneState.Multiple,
    };

    partial void OnThemeChanged(PaletteTheme value) => RequestRefresh();

    private void OnEditorChanged(object? sender, DiagramEditorChangedEventArgs args)
    {
        if (args.DocumentReplaced)
        {
            EndEdits();
        }

        if (args.ContentChanged || args.SelectionChanged || args.DocumentReplaced)
        {
            RequestRefresh();
        }
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args) => Canvas.LoadSettings();

    private void OnCommitRequested(object? sender, EventArgs args) => EndEdits();

    // Typing in a label box changes the editor while a refresh runs, so nested change events re-run the refresh once more.
    private void RequestRefresh()
    {
        if (isRefreshing)
        {
            refreshAgain = true;
            return;
        }

        isRefreshing = true;
        try
        {
            do
            {
                refreshAgain = false;
                Refresh();
            }
            while (refreshAgain);
        }
        finally
        {
            isRefreshing = false;
        }
    }

    private void Refresh()
    {
        var nodes = editor.SelectedNodes;
        var wires = editor.SelectedWires;
        var state = StateFor(nodes, wires);
        if (state != State)
        {
            EndEdits();
            State = state;
        }

        switch (state)
        {
            case PropertiesPaneState.Canvas:
                Canvas.Load();
                break;
            case PropertiesPaneState.Shape:
                Shape.Load(nodes[0], Theme);
                break;
            case PropertiesPaneState.Section:
                Section.Load(nodes[0], Theme);
                break;
            case PropertiesPaneState.Wire:
                Wire.Load(wires[0], Theme);
                break;
            case PropertiesPaneState.Multiple:
                Multiple.Load(nodes, wires, Theme);
                break;
            default:
                throw new InvalidOperationException($"Unknown pane state {state}.");
        }
    }

    private void EndEdits()
    {
        Shape.EndEdits();
        Section.EndEdits();
        Wire.EndEdits();
    }
}
