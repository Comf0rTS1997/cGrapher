using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Properties;

/// <summary>Pane shown with nothing selected: document counts and the canvas settings.</summary>
public sealed partial class PropertiesCanvasViewModel : ObservableObject
{
    private readonly DiagramEditor editor;
    private readonly EditorSettings settings;
    private readonly AppStrings strings;
    private bool isLoading;

    public PropertiesCanvasViewModel(DiagramEditor editor, EditorSettings settings, AppStrings strings)
    {
        this.editor = editor;
        this.settings = settings;
        this.strings = strings;
        Subtitle = string.Empty;
    }

    [ObservableProperty]
    public partial string Subtitle { get; private set; }

    [ObservableProperty]
    public partial bool ShowCanvasDots { get; set; }

    [ObservableProperty]
    public partial bool SnapToGrid { get; set; }

    [ObservableProperty]
    public partial bool SmartGuides { get; set; }

    /// <summary>Gets or sets the routing of new wires as an index in <see cref="DiagramRouting"/> order.</summary>
    [ObservableProperty]
    public partial int DefaultRoutingIndex { get; set; }

    public void Load()
    {
        var nodes = editor.Document.Nodes;
        var sections = nodes.Count(node => node.IsSection);
        Subtitle = string.Join(
            PropertiesText.Separator,
            strings.Plural(nodes.Count - sections, CountKeys.Shape),
            strings.Plural(sections, CountKeys.Section),
            strings.Plural(editor.Document.Wires.Count, CountKeys.Wire));
        LoadSettings();
    }

    public void LoadSettings()
    {
        isLoading = true;
        try
        {
            ShowCanvasDots = settings.ShowCanvasDots;
            SnapToGrid = settings.SnapToGrid;
            SmartGuides = settings.SmartGuides;
            DefaultRoutingIndex = (int)settings.DefaultWireRouting;
        }
        finally
        {
            isLoading = false;
        }
    }

    partial void OnShowCanvasDotsChanged(bool value)
    {
        if (!isLoading)
        {
            settings.ShowCanvasDots = value;
        }
    }

    partial void OnSnapToGridChanged(bool value)
    {
        if (!isLoading)
        {
            settings.SnapToGrid = value;
        }
    }

    partial void OnSmartGuidesChanged(bool value)
    {
        if (!isLoading)
        {
            settings.SmartGuides = value;
        }
    }

    partial void OnDefaultRoutingIndexChanged(int value)
    {
        // A segmented control briefly reports -1 while its selection moves.
        if (!isLoading && Enum.IsDefined((DiagramRouting)value))
        {
            settings.DefaultWireRouting = (DiagramRouting)value;
        }
    }
}
