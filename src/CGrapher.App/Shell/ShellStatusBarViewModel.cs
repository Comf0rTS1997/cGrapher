using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Shell;

/// <summary>Status bar state: active tool, cursor position, selection summary, minimap and zoom controls.</summary>
public sealed partial class ShellStatusBarViewModel : ObservableObject
{
    private const double PercentPerUnit = 100;
    private const double SliderMinimum = 0;
    private const string CursorKey = "ShellStatusCursor";
    private const string SelectedKey = "ShellStatusSelected";
    private const string CountsKey = "ShellStatusCounts";
    private const string ZoomPercentKey = "ShellStatusZoomPercent";

    // Ignores slider echoes of the value this view model just reported.
    private const double SliderTolerance = 0.5;

    private readonly DiagramEditor editor;
    private readonly EditorSettings settings;
    private readonly CanvasViewState view;
    private readonly AppStrings strings;

    public ShellStatusBarViewModel(DiagramEditor editor, EditorSettings settings, CanvasViewState view, AppStrings strings)
    {
        this.editor = editor;
        this.settings = settings;
        this.view = view;
        this.strings = strings;
        ZoomInCommand = new RelayCommand(view.RequestZoomIn);
        ZoomOutCommand = new RelayCommand(view.RequestZoomOut);
        FitCommand = new RelayCommand(view.RequestFit);
        ResetZoomCommand = new RelayCommand(view.RequestReset);
        editor.Changed += OnEditorChanged;
        settings.PropertyChanged += OnSettingsChanged;
        view.PropertyChanged += OnViewChanged;
    }

    public EditorTool ActiveTool => view.ActiveTool;

    public string ActiveToolName => EditorTools.Get(view.ActiveTool).DisplayName;

    /// <summary>Gets the world position under the pointer, for example "X 120   Y -40".</summary>
    public string CursorText => strings.Format(CursorKey, Math.Round(view.CursorWorldPosition.X), Math.Round(view.CursorWorldPosition.Y));

    /// <summary>Gets "N selected", or the shape and wire counts when nothing is selected.</summary>
    public string SelectionText
    {
        get
        {
            var selected = editor.SelectedIds.Count;
            if (selected > 0)
            {
                return strings.Format(SelectedKey, selected);
            }

            var shapes = editor.Document.Nodes.Count(node => !node.IsSection);
            return strings.Format(CountsKey, strings.Plural(shapes, CountKeys.Shape), strings.Plural(editor.Document.Wires.Count, CountKeys.Wire));
        }
    }

    public bool IsMinimapVisible
    {
        get => settings.MinimapVisible;
        set => settings.MinimapVisible = value;
    }

    public double ZoomSliderMinimum => SliderMinimum;

    public double ZoomSliderMaximum => CameraMath.SliderRange;

    /// <summary>Gets or sets the zoom on the logarithmic slider scale; setting asks the canvas to zoom.</summary>
    public double ZoomSliderValue
    {
        get => CameraMath.ZoomToSlider(view.Zoom);
        set
        {
            if (Math.Abs(value - ZoomSliderValue) < SliderTolerance)
            {
                return;
            }

            view.RequestZoomTo(CameraMath.SliderToZoom(value));
        }
    }

    public string ZoomPercentText => strings.Format(ZoomPercentKey, Math.Round(view.Zoom * PercentPerUnit));

    public RelayCommand ZoomInCommand { get; }

    public RelayCommand ZoomOutCommand { get; }

    public RelayCommand FitCommand { get; }

    public RelayCommand ResetZoomCommand { get; }

    private void OnEditorChanged(object? sender, DiagramEditorChangedEventArgs args)
    {
        if (args.ContentChanged || args.SelectionChanged)
        {
            OnPropertyChanged(nameof(SelectionText));
        }
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(EditorSettings.MinimapVisible))
        {
            OnPropertyChanged(nameof(IsMinimapVisible));
        }
    }

    private void OnViewChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(CanvasViewState.Zoom):
                OnPropertyChanged(nameof(ZoomSliderValue));
                OnPropertyChanged(nameof(ZoomPercentText));
                break;
            case nameof(CanvasViewState.CursorWorldPosition):
                OnPropertyChanged(nameof(CursorText));
                break;
            case nameof(CanvasViewState.ActiveTool):
                OnPropertyChanged(nameof(ActiveTool));
                OnPropertyChanged(nameof(ActiveToolName));
                break;
        }
    }
}
