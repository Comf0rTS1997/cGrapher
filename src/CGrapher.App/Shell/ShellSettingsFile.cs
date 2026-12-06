namespace CGrapher.App.Shell;

/// <summary>Where the editor settings are persisted; a null path keeps them in memory only.</summary>
public sealed record ShellSettingsFile(string? FilePath)
{
    private const string AppFolderName = "cGrapher";
    private const string FileName = "settings.json";

    /// <summary>The per-user file, %LocalAppData%\cGrapher\settings.json.</summary>
    public static ShellSettingsFile ForCurrentUser()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new ShellSettingsFile(Path.Combine(localAppData, AppFolderName, FileName));
    }
}
