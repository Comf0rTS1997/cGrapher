using CGrapher.App.Common;

namespace CGrapher.App.Tests;

public sealed class AppNotificationServiceTests
{
    private const string Message = "Exported diagram.png";

    [Fact]
    public void ShowSuccessRaisesShownWithTheDefaultDuration()
    {
        var service = new AppNotificationService();
        AppNotification? shown = null;
        service.Shown += (_, notification) => shown = notification;

        service.ShowSuccess(Message);

        Assert.Equal(new AppNotification(AppNotificationSeverity.Success, Message, AppNotificationService.DefaultDuration), shown);
        Assert.Equal(shown, service.Current);
    }

    [Fact]
    public void ANewMessageReplacesTheCurrentOne()
    {
        var service = new AppNotificationService();
        service.ShowInfo(Message);

        service.ShowError("Couldn't export.");

        Assert.Equal(AppNotificationSeverity.Error, service.Current?.Severity);
    }

    [Fact]
    public void DismissClearsTheMessageAndRaisesDismissedOnce()
    {
        var service = new AppNotificationService();
        var dismissed = 0;
        service.Dismissed += (_, _) => dismissed++;
        service.ShowWarning(Message);

        service.Dismiss();
        service.Dismiss();

        Assert.Null(service.Current);
        Assert.Equal(1, dismissed);
    }

    [Fact]
    public void ShowKeepsAMessageWithoutAutoDismiss()
    {
        var service = new AppNotificationService();

        service.Show(new AppNotification(AppNotificationSeverity.Warning, Message, null));

        Assert.Null(service.Current?.AutoDismiss);
    }

    [Fact]
    public void ShowRejectsBlankMessagesAndNonPositiveDelays()
    {
        var service = new AppNotificationService();

        Assert.Throws<ArgumentException>(() => service.ShowInfo(" "));
        Assert.Throws<ArgumentOutOfRangeException>(() => service.Show(new AppNotification(AppNotificationSeverity.Info, Message, TimeSpan.Zero)));
    }
}
