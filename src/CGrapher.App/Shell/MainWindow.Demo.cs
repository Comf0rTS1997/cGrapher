using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace CGrapher.App.Shell;

public sealed partial class MainWindow
{
    private const int FirstRow = 0;
    private const int SingleRowSpan = 1;
    private const double DemoExitShownOpacity = 1;
    private const double DemoExitHiddenOpacity = 0;

    // Long enough to reach the exit button after moving the pointer, short enough to leave the demo clean.
    private static readonly TimeSpan demoExitIdleDuration = TimeSpan.FromMilliseconds(2500);
    private static readonly TimeSpan demoExitFadeDuration = TimeSpan.FromMilliseconds(250);

    private AppWindowPresenter? presenterBeforeDemo;
    private bool maximizedBeforeDemo;

    private DispatcherQueueTimer CreateDemoExitTimer()
    {
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = demoExitIdleDuration;
        timer.IsRepeating = false;
        timer.Tick += OnDemoExitTimerTick;
        return timer;
    }

    private void ApplyDemoMode()
    {
        var demo = ViewModel.IsDemoActive;
        ApplyDemoLayout(demo);
        if (demo)
        {
            EnterFullScreen();
            RevealDemoExit();
        }
        else
        {
            demoExitTimer.Stop();
            LeaveFullScreen();
        }

        // Queued behind the layout change, which moves focus off a collapsing command bar button.
        DispatcherQueue.TryEnqueue(canvas.FocusSurface);
    }

    // Only the canvas stays, edge to edge; the pane slot collapses without touching the pane setting.
    private void ApplyDemoLayout(bool demo)
    {
        var chrome = demo ? Visibility.Collapsed : Visibility.Visible;
        AppTitleBar.Visibility = chrome;
        CommandBarHost.Visibility = chrome;
        StatusBarHost.Visibility = chrome;
        NotificationHost.Visibility = chrome;
        PaneSlot.Visibility = chrome;
        DemoExitSurface.Visibility = demo ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetRow(ContentGrid, demo ? FirstRow : contentRow);
        Grid.SetRowSpan(ContentGrid, demo ? RootGrid.RowDefinitions.Count : SingleRowSpan);
        ContentGrid.Padding = demo ? default : contentPadding;
        CanvasHost.BorderThickness = demo ? default : canvasBorderThickness;
        CanvasHost.CornerRadius = demo ? default : canvasCornerRadius;
    }

    // The inert snapshot window keeps its size, so only a real window goes full screen.
    private void EnterFullScreen()
    {
        if (!inputMode.IsInteractive)
        {
            return;
        }

        presenterBeforeDemo = AppWindow.Presenter;
        maximizedBeforeDemo = AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Maximized };
        AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
    }

    // The earlier presenter keeps its minimum size; a maximized window must also come back maximized.
    private void LeaveFullScreen()
    {
        if (presenterBeforeDemo is not { } presenter)
        {
            return;
        }

        presenterBeforeDemo = null;
        AppWindow.SetPresenter(presenter);
        if (maximizedBeforeDemo && presenter is OverlappedPresenter { State: not OverlappedPresenterState.Maximized } overlapped)
        {
            overlapped.Maximize();
        }
    }

    // The inert snapshot window never sees a pointer, so its exit button stays shown.
    private void RevealDemoExit()
    {
        DemoExitSurface.Opacity = DemoExitShownOpacity;
        demoExitTimer.Stop();
        if (inputMode.IsInteractive)
        {
            demoExitTimer.Start();
        }
    }

    // A pointer resting on the button keeps it, so it never fades out from under a click.
    private void OnDemoExitTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (DemoExitButton.IsPointerOver)
        {
            sender.Start();
            return;
        }

        DemoExitSurface.Opacity = DemoExitHiddenOpacity;
    }

    private void OnRootPointerMoved(object sender, PointerRoutedEventArgs args)
    {
        if (ViewModel.IsDemoActive)
        {
            RevealDemoExit();
        }
    }
}
