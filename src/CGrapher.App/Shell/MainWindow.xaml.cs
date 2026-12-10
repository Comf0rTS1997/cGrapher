using System.ComponentModel;
using CGrapher.App.Canvas;
using CGrapher.App.Common;
using CGrapher.App.Properties;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace CGrapher.App.Shell;

/// <summary>Main window shell: title bar, command bar, status bar, the canvas and properties pane hosts, and the demo mode layout.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Smallest window width in effective pixels.</summary>
    public const int MinimumWidth = 1000;

    /// <summary>Smallest window height in effective pixels.</summary>
    public const int MinimumHeight = 640;

    private const string IconFolderName = "Assets";
    private const string IconFileName = "AppIcon.ico";
    private const string WidthPropertyPath = "Width";
    private const double CollapsedPaneWidth = 0;
    private static readonly TimeSpan paneAnimationDuration = TimeSpan.FromMilliseconds(250);

    // The demo's cubic-bezier(.1, .9, .2, 1) pane transition.
    private static readonly Point paneEaseControlPoint1 = new(0.1, 0.9);
    private static readonly Point paneEaseControlPoint2 = new(0.2, 1);

    private readonly ShellCommandBar commandBar;
    private readonly CanvasView canvas;
    private readonly PendingEditCoordinator pendingEdits;
    private readonly AppNotificationService notifications;
    private readonly AppInputMode inputMode;
    private readonly AppInputTrace trace;
    private readonly int contentRow;
    private readonly Thickness contentPadding;
    private readonly Thickness canvasBorderThickness;
    private readonly CornerRadius canvasCornerRadius;
    private readonly DispatcherQueueTimer demoExitTimer;
    private Storyboard? paneStoryboard;
    private bool closeConfirmed;
    private bool focusedOnce;

    public MainWindow(
        ShellViewModel viewModel,
        ShellCommandBar commandBar,
        ShellStatusBar statusBar,
        ShellWindowContext context,
        ShellThemeService themeService,
        ShellKeyboardShortcuts shortcuts,
        CanvasView canvas,
        PropertiesPane propertiesPane,
        AppNotificationBar notificationBar,
        AppNotificationService notifications,
        PendingEditCoordinator pendingEdits,
        AppInputMode inputMode,
        AppInputTrace trace)
    {
        ViewModel = viewModel;
        this.commandBar = commandBar;
        this.canvas = canvas;
        this.pendingEdits = pendingEdits;
        this.notifications = notifications;
        this.inputMode = inputMode;
        this.trace = trace;
        InitializeComponent();

        // Demo mode changes these and puts back the values the XAML gave them.
        contentRow = Grid.GetRow(ContentGrid);
        contentPadding = ContentGrid.Padding;
        canvasBorderThickness = CanvasHost.BorderThickness;
        canvasCornerRadius = CanvasHost.CornerRadius;
        demoExitTimer = CreateDemoExitTimer();

        // Window bindings otherwise wait for Activated, which a window shown without activation never raises.
        Bindings.Initialize();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, IconFolderName, IconFileName));
        CommandBarHost.Child = commandBar;
        StatusBarHost.Child = statusBar;
        CanvasHost.Child = canvas;
        PaneHost.Child = propertiesPane;
        NotificationHost.Child = notificationBar;
        notificationBar.CastShadowOn(CanvasHost);
        CanvasSurfaceChrome.CastShadow(DemoExitSurface, CanvasHost);
        DemoExitSurface.OpacityTransition = new ScalarTransition { Duration = demoExitFadeDuration };
        context.Attach(this);
        themeService.Start();
        shortcuts.Attach(RootGrid);
        Title = viewModel.WindowTitle;
        ApplyPaneVisibility();
        AppTitleBar.Loaded += OnTitleBarLoaded;
        AppWindow.Closing += OnAppWindowClosing;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        viewModel.CloseRequested += OnCloseRequested;
        RootGrid.GettingFocus += OnRootGettingFocus;
        RootGrid.LosingFocus += OnRootLosingFocus;
        RootGrid.PointerMoved += OnRootPointerMoved;
        canvas.DropFailed += OnCanvasDropFailed;
        Activated += OnActivated;
        Closed += OnClosed;
    }

    public ShellViewModel ViewModel { get; }

    /// <summary>Completes once the canvas camera has settled, for snapshot captures.</summary>
    public Task WaitForCanvasIdleAsync()
    {
        return canvas.WaitForIdleAsync();
    }

    /// <summary>Opens the app menu; completes once it is shown, for snapshot captures.</summary>
    public Task OpenAppMenuAsync()
    {
        return commandBar.OpenAppMenuAsync();
    }

    /// <summary>Opens the canvas label editor on a node, wire or section, for snapshot captures.</summary>
    public void EditCanvasLabel(string objectId)
    {
        canvas.EditLabel(objectId);
    }

    /// <summary>Gets the open canvas label editor's bounds in canvas coordinates, or null while it is closed.</summary>
    public Rect? CanvasLabelEditorBounds => canvas.LabelEditorBounds;

    private double ExpandedPaneSlotWidth => PaneHost.Width + PaneHost.Margin.Left + PaneHost.Margin.Right;

    private void OnTitleBarLoaded(object sender, RoutedEventArgs args)
    {
        AppTitleBar.Loaded -= OnTitleBarLoaded;
        AppTitleBar.XamlRoot.Changed += OnXamlRootChanged;
        ApplyScaleDependentMetrics();
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        ApplyScaleDependentMetrics();
    }

    private void ApplyScaleDependentMetrics()
    {
        // AppWindow APIs work in physical pixels, so convert at the current display scale.
        var scale = AppTitleBar.XamlRoot.RasterizationScale;
        CaptionButtonsColumn.Width = new GridLength(AppWindow.TitleBar.RightInset / scale);
        if (AppWindow.Presenter is not OverlappedPresenter presenter)
        {
            return;
        }

        presenter.PreferredMinimumWidth = (int)Math.Ceiling(MinimumWidth * scale);
        presenter.PreferredMinimumHeight = (int)Math.Ceiling(MinimumHeight * scale);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(ShellViewModel.WindowTitle):
                Title = ViewModel.WindowTitle;
                break;
            case nameof(ShellViewModel.IsPaneVisible):
                ApplyPaneVisibility();
                break;
            case nameof(ShellViewModel.IsDemoActive):
                ApplyDemoMode();
                break;
        }
    }

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (closeConfirmed)
        {
            return;
        }

        // Closing waits for the save prompt; the window closes later through CloseRequested.
        args.Cancel = true;
        pendingEdits.CommitAll();
        if (ViewModel.ExitCommand.CanExecute(null))
        {
            ViewModel.ExitCommand.Execute(null);
        }
    }

    private void OnCloseRequested(object? sender, EventArgs args)
    {
        closeConfirmed = true;
        Close();
    }

    // A closed window must not react to document changes any more, such as a label committed while the content unloads.
    private void OnClosed(object sender, WindowEventArgs args)
    {
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.CloseRequested -= OnCloseRequested;
        Activated -= OnActivated;
        RootGrid.GettingFocus -= OnRootGettingFocus;
        RootGrid.LosingFocus -= OnRootLosingFocus;
        RootGrid.PointerMoved -= OnRootPointerMoved;
        canvas.DropFailed -= OnCanvasDropFailed;
        demoExitTimer.Stop();
    }

    private void OnCanvasDropFailed(object? sender, string message)
    {
        notifications.ShowError(message);
    }

    // The first activation hands keyboard focus to the canvas once the framework has placed its initial focus.
    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            // Keys released while another window is active never reach the canvas, so a held Space is let go now.
            canvas.ReleaseHeldKeys();
            return;
        }

        if (focusedOnce)
        {
            return;
        }

        focusedOnce = true;
        DispatcherQueue.TryEnqueue(canvas.FocusSurface);
    }

    // Clicking a command, status bar or demo exit button leaves keyboard focus where it was, normally on the canvas; the zoom slider still takes it for its arrow keys.
    private void OnRootGettingFocus(UIElement sender, GettingFocusEventArgs args)
    {
        if (args.FocusState != FocusState.Pointer || args.NewFocusedElement is not ButtonBase target)
        {
            return;
        }

        if (IsWithin(target, CommandBarHost) || IsWithin(target, StatusBarHost) || IsWithin(target, DemoExitSurface))
        {
            args.TryCancel();
        }
    }

    // A click ending on a non-focusable element, like the canvas host holding the capture, would park focus on the root scroll viewer.
    private void OnRootLosingFocus(UIElement sender, LosingFocusEventArgs args)
    {
        if (args.FocusState != FocusState.Pointer || args.NewFocusedElement is not DependencyObject target || !IsAboveContent(target))
        {
            return;
        }

        var kept = args.TryCancel();
        trace.Write(
            CanvasInputTraceText.FocusArea,
            $"pointer focus kept {CanvasInputTraceText.Describe(args.OldFocusedElement)} instead of {CanvasInputTraceText.Describe(target)} cancelled={kept}");
    }

    private bool IsAboveContent(DependencyObject element) => !ReferenceEquals(element, RootGrid) && IsWithin(RootGrid, element);

    private static bool IsWithin(DependencyObject element, DependencyObject ancestor)
    {
        for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private void ApplyPaneVisibility()
    {
        var visible = ViewModel.IsPaneVisible;
        if (visible)
        {
            PaneHost.Visibility = Visibility.Visible;
        }

        if (!RootGrid.IsLoaded)
        {
            StopPaneAnimation();
            PaneSlot.Width = visible ? double.NaN : CollapsedPaneWidth;
            PaneHost.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        AnimatePaneSlot(visible ? ExpandedPaneSlotWidth : CollapsedPaneWidth);
    }

    private void AnimatePaneSlot(double targetWidth)
    {
        // Pin the current width so an interrupted animation continues from where it is instead of jumping.
        var currentWidth = PaneSlot.ActualWidth;
        StopPaneAnimation();
        PaneSlot.Width = currentWidth;

        var frame = new SplineDoubleKeyFrame
        {
            KeyTime = paneAnimationDuration,
            Value = targetWidth,
            KeySpline = new KeySpline { ControlPoint1 = paneEaseControlPoint1, ControlPoint2 = paneEaseControlPoint2 },
        };

        var animation = new DoubleAnimationUsingKeyFrames { EnableDependentAnimation = true };
        animation.KeyFrames.Add(frame);
        Storyboard.SetTarget(animation, PaneSlot);
        Storyboard.SetTargetProperty(animation, WidthPropertyPath);
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Completed += OnPaneStoryboardCompleted;
        paneStoryboard = storyboard;
        storyboard.Begin();
    }

    // Only the running storyboard is subscribed, because StopPaneAnimation detaches replaced ones.
    private void OnPaneStoryboardCompleted(object? sender, object args)
    {
        StopPaneAnimation();
        var visible = ViewModel.IsPaneVisible;
        PaneSlot.Width = visible ? double.NaN : CollapsedPaneWidth;
        PaneHost.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }

    private void StopPaneAnimation()
    {
        if (paneStoryboard is null)
        {
            return;
        }

        paneStoryboard.Completed -= OnPaneStoryboardCompleted;
        paneStoryboard.Stop();
        paneStoryboard = null;
    }
}
