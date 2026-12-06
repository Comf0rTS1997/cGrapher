namespace CGrapher.App.Common;

/// <summary>Shows short, non-blocking messages in the notification bar, each replacing the last; messages that need acknowledgement belong in a dialog.</summary>
public sealed class AppNotificationService
{
    /// <summary>How long a message stays when the caller does not choose; long enough to read two sentences.</summary>
    public static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(8);

    /// <summary>Raised when a message should be shown.</summary>
    public event EventHandler<AppNotification>? Shown;

    /// <summary>Raised when the current message should go away.</summary>
    public event EventHandler? Dismissed;

    /// <summary>Gets the message on display, or null when the bar is closed.</summary>
    public AppNotification? Current { get; private set; }

    public void Show(AppNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.Message);
        if (notification.AutoDismiss is { } duration && duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(notification), duration, "The auto-dismiss delay must be positive.");
        }

        Current = notification;
        Shown?.Invoke(this, notification);
    }

    /// <summary>Shows a message that dismisses itself after <see cref="DefaultDuration"/>.</summary>
    public void Show(AppNotificationSeverity severity, string message) => Show(new AppNotification(severity, message, DefaultDuration));

    public void ShowInfo(string message) => Show(AppNotificationSeverity.Info, message);

    public void ShowSuccess(string message) => Show(AppNotificationSeverity.Success, message);

    public void ShowWarning(string message) => Show(AppNotificationSeverity.Warning, message);

    public void ShowError(string message) => Show(AppNotificationSeverity.Error, message);

    /// <summary>Closes the current message, for example when the user closed the bar.</summary>
    public void Dismiss()
    {
        if (Current is null)
        {
            return;
        }

        Current = null;
        Dismissed?.Invoke(this, EventArgs.Empty);
    }
}
