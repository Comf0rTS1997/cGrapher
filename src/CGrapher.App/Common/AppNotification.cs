namespace CGrapher.App.Common;

/// <summary>One message for the shared notification bar; a null AutoDismiss keeps it until the user closes it.</summary>
public sealed record AppNotification(AppNotificationSeverity Severity, string Message, TimeSpan? AutoDismiss);
