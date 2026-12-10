using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Interaction;
using CGrapher.Core.Settings;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>The diagram canvas: Win2D rendering of the document and overlay, input forwarding to CanvasInteraction, and the floating tools.</summary>
public sealed partial class CanvasView : UserControl
{
    private const string ShapeEditorStyleKey = "CanvasLabelEditorShapeStyle";
    private const string WireEditorStyleKey = "CanvasLabelEditorWireStyle";
    private const string SectionEditorStyleKey = "CanvasLabelEditorSectionStyle";
    private const string DangerIconStyleKey = "CanvasDangerIconStyle";

    private readonly DiagramEditor editor;
    private readonly CanvasViewState viewState;
    private readonly EditorSettings settings;
    private readonly CanvasInteractionFactory interactionFactory;
    private readonly CanvasImageDrop imageDrop;
    private readonly AppStrings strings;
    private readonly PendingEditCoordinator pendingEdits;
    private readonly HighContrastMonitor highContrast;
    private readonly AppInputMode inputMode;
    private readonly AppInputTrace trace;

    // The camera, scene index, Win2D caches and helpers below serve this one control and its device, so they are composed here.
    private readonly CameraState camera = new();
    private readonly CameraAnimator animator;
    private readonly CameraPanTracker panTracker = new();
    private readonly CanvasSceneIndex scene;
    private readonly CanvasDeviceResources resources;
    private readonly CanvasRenderer renderer;
    private readonly CanvasLabelEditor labelEditor;
    private readonly CanvasContextMenu contextMenu;
    private CanvasInteraction? interaction;
    private CanvasColors colors;

    public CanvasView(CanvasViewServices services, CanvasToolboxViewModel toolbox)
    {
        editor = services.Editor;
        viewState = services.ViewState;
        interactionFactory = services.InteractionFactory;
        imageDrop = services.ImageDrop;
        strings = services.Strings;
        pendingEdits = services.PendingEdits;
        highContrast = services.HighContrast;
        inputMode = services.InputMode;
        trace = services.InputTrace;
        resources = new CanvasDeviceResources(services.TextFont);
        settings = editor.Settings;
        animator = new CameraAnimator(camera);
        scene = new CanvasSceneIndex(editor);
        renderer = new CanvasRenderer(scene, resources);
        InitializeComponent();
        Toolbox.ViewModel = toolbox;
        ShapePicker.ViewModel = new CanvasShapePickerViewModel(OnShapeChosen, OnLooseEndChosen);
        labelEditor = new CanvasLabelEditor(editor, camera, CreateEditorParts(), services.TextFont, trace);
        labelEditor.Ended += OnLabelEditorEnded;
        contextMenu = new CanvasContextMenu(editor, viewState, strings, EditLabel, (Style)Resources[DangerIconStyleKey]);
        colors = CanvasThemeResources.ResolveColors(ActualTheme, highContrast.IsOn);
        Minimap.Attach(scene, camera);
        ShapePickerFlyout.OverlayInputPassThroughElement = this;
        Toolbox.CastShadowOn(SurfaceHost);
        Minimap.CastShadowOn(SurfaceHost);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ActualThemeChanged += OnActualThemeChanged;
    }

    /// <summary>Gives the drawing surface keyboard focus, so tool keys and shortcuts reach the canvas.</summary>
    public void FocusSurface()
    {
        FocusSurface(FocusState.Programmatic);
    }

    /// <summary>Lets go of a held Space, whose release another window received.</summary>
    public void ReleaseHeldKeys()
    {
        interaction?.FocusLost();
    }

    /// <summary>Opens the in-place editor on the label of a node, wire or section, as the "Edit text" command does.</summary>
    public void EditLabel(string objectId)
    {
        interaction?.EditLabel(objectId);
    }

    /// <summary>Gets the open label editor's bounds in canvas coordinates, or null while it is closed.</summary>
    public Rect? LabelEditorBounds => labelEditor.BoundsIn(this);

    private bool IsMinimapShown => settings.MinimapVisible && !viewState.IsReadOnly;

    // Never in a non-interactive window, which XAML focus would activate, nor away from an open label editor, whose blur commits it.
    private void FocusSurface(FocusState state)
    {
        if (!inputMode.IsInteractive)
        {
            return;
        }

        if (labelEditor.IsOpen)
        {
            trace.Write(CanvasInputTraceText.FocusArea, $"canvas focus skipped state={state} editing={labelEditor.EditingId}");
            return;
        }

        if (!Surface.Focus(state))
        {
            trace.Write(CanvasInputTraceText.FocusArea, $"canvas focus refused state={state}");
        }
    }

    private CanvasLabelEditorParts CreateEditorParts() => new(
        EditorFrame,
        EditorTransform,
        EditorBox,
        Surface,
        (Style)Resources[ShapeEditorStyleKey],
        (Style)Resources[WireEditorStyleKey],
        (Style)Resources[SectionEditorStyleKey]);

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (interaction is not null)
        {
            return;
        }

        interaction = interactionFactory.Create(camera, animator, panTracker, resources.Text);
        Subscribe(interaction);
        AttachTrace(interaction);
        editor.Changed += OnEditorChanged;
        settings.PropertyChanged += OnSettingsChanged;
        viewState.PropertyChanged += OnViewStateChanged;
        resources.Images.ImageLoaded += OnImageLoaded;
        pendingEdits.CommitRequested += OnCommitRequested;
        highContrast.Changed += OnHighContrastChanged;
        renderer.Attach();
        Surface.Draw += OnSurfaceDraw;
        ApplyTheme();
        ApplyReadOnly(false);
        SurfaceHost.SetCursor(interaction.Cursor);
        if (SurfaceHost.ActualWidth > 0 && SurfaceHost.ActualHeight > 0)
        {
            interaction.ViewportResized(SurfaceHost.ActualWidth, SurfaceHost.ActualHeight);
        }

        InvalidateScene();
        FocusSurface();
    }

    // Win2D event handlers keep the control alive, so everything is detached when it leaves the tree.
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        if (interaction is null || IsLoaded)
        {
            return;
        }

        labelEditor.Commit();
        StopTicking();
        DetachTrace(interaction);
        Unsubscribe(interaction);
        interaction.Dispose();
        interaction = null;
        gesturePointerId = null;
        labelEditorFocusPending = false;
        editor.Changed -= OnEditorChanged;
        settings.PropertyChanged -= OnSettingsChanged;
        viewState.PropertyChanged -= OnViewStateChanged;
        resources.Images.ImageLoaded -= OnImageLoaded;
        pendingEdits.CommitRequested -= OnCommitRequested;
        highContrast.Changed -= OnHighContrastChanged;
        Surface.Draw -= OnSurfaceDraw;
        resources.Release();
        renderer.Detach();
    }

    private void OnEditorChanged(object? sender, DiagramEditorChangedEventArgs args)
    {
        if (args.ContentChanged || args.DocumentReplaced)
        {
            scene.Invalidate();
        }

        if (args.DocumentReplaced)
        {
            resources.ForgetDocument();
            labelEditor.Abandon();
        }
        else if (labelEditor.EditingId is { } editingId && !editor.Document.ContainsObject(editingId))
        {
            labelEditor.Abandon();
            interaction?.LabelEditEnded();
        }

        if (args.ContentChanged)
        {
            resources.PruneIfOversized(editor.Document);
        }

        labelEditor.Refresh(colors);
        InvalidateScene();
    }

    // A command can run while the in-place editor has focus, so its text is committed first and focus goes back to the canvas.
    private void OnCommitRequested(object? sender, EventArgs args)
    {
        if (!labelEditor.IsOpen)
        {
            return;
        }

        labelEditor.Commit();
        FocusSurface();
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(EditorSettings.MinimapVisible))
        {
            Minimap.SetShown(IsMinimapShown, true);
        }
        else if (args.PropertyName == nameof(EditorSettings.ShowCanvasDots))
        {
            Surface.Invalidate();
        }
        else if (args.PropertyName is nameof(EditorSettings.DefaultFontFamily) or nameof(EditorSettings.DefaultFontSize))
        {
            // The editor already gave the spatial index the new metrics, so labelled wires are filed again on this redraw.
            resources.ForgetFonts();
            labelEditor.Refresh(colors);
            InvalidateScene();
        }
    }

    private void OnViewStateChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(CanvasViewState.IsReadOnly))
        {
            ApplyReadOnly(true);
        }
    }

    // A read-only canvas shows only the diagram: no toolbox, minimap or selection, while the settings stay as they are.
    private void ApplyReadOnly(bool animate)
    {
        var readOnly = viewState.IsReadOnly;
        Toolbox.Visibility = readOnly ? Visibility.Collapsed : Visibility.Visible;
        Minimap.SetShown(IsMinimapShown, animate);
        scene.HidesSelection = readOnly;
        InvalidateScene();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        ApplyTheme();
    }

    private void OnHighContrastChanged(object? sender, EventArgs args)
    {
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        colors = CanvasThemeResources.ResolveColors(ActualTheme, highContrast.IsOn);
        Minimap.SetColors(colors);
        labelEditor.Refresh(colors);
        Surface.Invalidate();
    }

    private void OnImageLoaded(object? sender, EventArgs args)
    {
        Surface.Invalidate();
    }

    private void InvalidateScene()
    {
        Surface.Invalidate();
        Minimap.Invalidate();
    }
}
