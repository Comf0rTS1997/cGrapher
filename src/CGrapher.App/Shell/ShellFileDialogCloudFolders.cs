namespace CGrapher.App.Shell;

/// <summary>The OneDrive folders of the current user; files saved below them are uploaded to the cloud.</summary>
public sealed class ShellFileDialogCloudFolders
{
    // OneDrive sets these for the personal account, the work account and whichever of them is primary.
    private static readonly string[] environmentVariables = ["OneDrive", "OneDriveConsumer", "OneDriveCommercial"];

    private readonly string[] roots;

    public ShellFileDialogCloudFolders(IEnumerable<string?> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        this.roots =
        [
            .. roots
                .Where(root => !string.IsNullOrWhiteSpace(root) && Path.IsPathFullyQualified(root))
                .Select(root => AsFolderPrefix(root!))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>Gets the normalized folder prefixes, each ending in a directory separator.</summary>
    public IReadOnlyList<string> Roots => roots;

    /// <summary>Reads the OneDrive folders from the environment variables OneDrive sets for the signed-in user.</summary>
    public static ShellFileDialogCloudFolders FromEnvironment()
    {
        return new ShellFileDialogCloudFolders(environmentVariables.Select(Environment.GetEnvironmentVariable));
    }

    /// <summary>Returns true when the path lies inside one of the OneDrive folders.</summary>
    public bool Contains(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        return roots.Any(root => fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase));
    }

    // The trailing separator keeps "C:\Users\me\OneDrive" from matching "C:\Users\me\OneDriveBackup".
    private static string AsFolderPrefix(string root)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
    }
}
