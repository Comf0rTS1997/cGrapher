using CGrapher.App.Common;

namespace CGrapher.App.Shell;

/// <summary>Tells the user when a file they just saved sits in a OneDrive folder and will therefore be uploaded.</summary>
public sealed class ShellFileDialogCloudNotice
{
    private const string MessageKey = "ShellFileDialogCloudMessage";

    private readonly ShellFileDialogCloudFolders cloudFolders;
    private readonly AppNotificationService notifications;
    private readonly AppStrings strings;

    public ShellFileDialogCloudNotice(ShellFileDialogCloudFolders cloudFolders, AppNotificationService notifications, AppStrings strings)
    {
        this.cloudFolders = cloudFolders;
        this.notifications = notifications;
        this.strings = strings;
    }

    /// <summary>Shows an unobtrusive warning after a save to a cloud-synced folder; does nothing for local folders.</summary>
    public void WarnIfSynced(string savedPath)
    {
        if (!cloudFolders.Contains(savedPath))
        {
            return;
        }

        notifications.ShowWarning(strings.Format(MessageKey, Path.GetFileName(savedPath)));
    }
}
