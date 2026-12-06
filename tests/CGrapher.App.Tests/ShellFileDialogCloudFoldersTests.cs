using CGrapher.App.Shell;

namespace CGrapher.App.Tests;

public sealed class ShellFileDialogCloudFoldersTests
{
    private const string PersonalRoot = @"C:\Users\ada\OneDrive";
    private const string WorkRoot = @"C:\Users\ada\OneDrive - Contoso\";

    [Theory]
    [InlineData(@"C:\Users\ada\OneDrive\diagram.cgraph")]
    [InlineData(@"C:\Users\ada\OneDrive\Documents\Plans\diagram.cgraph")]
    [InlineData(@"c:\users\ADA\onedrive\diagram.cgraph")]
    [InlineData(@"C:\Users\ada\OneDrive - Contoso\diagram.cgraph")]
    [InlineData(@"C:\Users\ada\OneDrive\..\OneDrive\diagram.cgraph")]
    public void ContainsPathsInsideAnyOneDriveFolder(string path)
    {
        var folders = new ShellFileDialogCloudFolders([PersonalRoot, WorkRoot]);

        Assert.True(folders.Contains(path));
    }

    [Theory]
    [InlineData(@"C:\Users\ada\OneDriveBackup\diagram.cgraph")]
    [InlineData(@"C:\Users\ada\diagram.cgraph")]
    [InlineData(@"D:\OneDrive\diagram.cgraph")]
    [InlineData(@"C:\Users\ada\OneDrive\..\diagram.cgraph")]
    public void DoesNotContainPathsOutsideTheOneDriveFolders(string path)
    {
        var folders = new ShellFileDialogCloudFolders([PersonalRoot, WorkRoot]);

        Assert.False(folders.Contains(path));
    }

    [Fact]
    public void IgnoresUnsetBlankAndRelativeRoots()
    {
        var folders = new ShellFileDialogCloudFolders([null, "", "  ", @"relative\OneDrive"]);

        Assert.Empty(folders.Roots);
        Assert.False(folders.Contains(@"C:\Users\ada\OneDrive\diagram.cgraph"));
    }

    [Fact]
    public void CollapsesRootsThatDifferOnlyInCaseOrTrailingSeparator()
    {
        var folders = new ShellFileDialogCloudFolders([PersonalRoot, PersonalRoot.ToUpperInvariant() + @"\"]);

        Assert.Equal([PersonalRoot + @"\"], folders.Roots);
    }
}
