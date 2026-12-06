namespace CGrapher.App.Shell;

/// <summary>The file the user chose and the zero-based index of the file type filter selected at the time.</summary>
public sealed record ShellFileDialogResult(string Path, int FilterIndex);
