using CGrapher.App.Canvas;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Common;

/// <summary>The one notification bar, floating above the bottom of the canvas; it shows whatever <see cref="AppNotificationService"/> reports.</summary>
public sealed partial class AppNotificationBar : UserControl
{
    private readonly AppNotificationService notifications;
    private readonly DispatcherQueueTimer dismissTimer;

    public AppNotificationBar(AppNotificationService notifications)
    {
        this.notifications = notifications;
        InitializeComponent();
        dismissTimer = DispatcherQueue.CreateTimer();
        dismissTimer.IsRepeating = false;
        dismissTimer.Tick += OnDismissTimerTick;

        // The bar is a singleton that lives as long as the service, so the handlers are never detached.
        notifications.Shown += OnShown;
        notifications.Dismissed += OnDismissed;
    }

    /// <summary>Lifts the bar and casts its shadow onto the element behind it.</summary>
    public void CastShadowOn(UIElement receiver) => CanvasSurfaceChrome.CastShadow(Bar, receiver);

    private static InfoBarSeverity ToInfoBarSeverity(AppNotificationSeverity severity) => severity switch
    {
        AppNotificationSeverity.Info => InfoBarSeverity.Informational,
        AppNotificationSeverity.Success => InfoBarSeverity.Success,
        AppNotificationSeverity.Warning => InfoBarSeverity.Warning,
        AppNotificationSeverity.Error => InfoBarSeverity.Error,
        _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, "Unknown notification severity."),
    };

    // Background work may report too, so anything off the UI thread is handed over to it.
    private void OnShown(object? sender, AppNotification notification)
    {
        if (!DispatcherQueue.HasThreadAccess)
        {
            DispatcherQueue.TryEnqueue(() => Present(notification));
            return;
        }

        Present(notification);
    }

    private void OnDismissed(object? sender, EventArgs args)
    {
        if (!DispatcherQueue.HasThreadAccess)
        {
            DispatcherQueue.TryEnqueue(Hide);
            return;
        }

        Hide();
    }

    private void Present(AppNotification notification)
    {
        dismissTimer.Stop();
        Bar.Severity = ToInfoBarSeverity(notification.Severity);
        Bar.Message = notification.Message;
        Bar.IsOpen = true;
        if (notification.AutoDismiss is { } duration)
        {
            dismissTimer.Interval = duration;
            dismissTimer.Start();
        }
    }

    private void Hide()
    {
        dismissTimer.Stop();
        Bar.IsOpen = false;
    }

    private void OnBarClosed(InfoBar sender, InfoBarClosedEventArgs args)
    {
        dismissTimer.Stop();
        if (args.Reason == InfoBarCloseReason.CloseButton)
        {
            notifications.Dismiss();
        }
    }

    private void OnDismissTimerTick(DispatcherQueueTimer sender, object args)
    {
        notifications.Dismiss();
    }
}
