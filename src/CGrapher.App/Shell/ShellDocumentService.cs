using System.Runtime.InteropServices;
using System.Text;
using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Serialization;

namespace CGrapher.App.Shell;

/// <summary>New, open, save and discard-confirmation for the single open diagram.</summary>
public sealed partial class ShellDocumentService
{
    private const int FileBufferSize = 4096;
    private const string TempFileSuffix = ".tmp";
    private const string UntitledNameKey = "ShellUntitledDocument";
    private const string OpenFailedKey = "ShellOpenFailedTitle";
    private const string SaveFailedKey = "ShellSaveFailedTitle";
    private const string FileDialogFailedKey = "ShellFileDialogFailedTitle";

    // .cgraph files are UTF-8 without a byte order mark, as File.WriteAllText wrote them.
    private static readonly Encoding fileEncoding = new UTF8Encoding(false);

    private readonly DiagramEditor editor;
    private readonly ShellDialogService dialogs;
    private readonly ShellFilePicker picker;
    private readonly ShellFileDialogCloudNotice cloudNotice;
    private readonly PendingEditCoordinator pendingEdits;
    private readonly AppStrings strings;

    public ShellDocumentService(
        DiagramEditor editor,
        ShellDialogService dialogs,
        ShellFilePicker picker,
        ShellFileDialogCloudNotice cloudNotice,
        PendingEditCoordinator pendingEdits,
        AppStrings strings)
    {
        this.editor = editor;
        this.dialogs = dialogs;
        this.picker = picker;
        this.cloudNotice = cloudNotice;
        this.pendingEdits = pendingEdits;
        this.strings = strings;
    }

    /// <summary>Raised when the document's file path changes.</summary>
    public event EventHandler? FilePathChanged;

    /// <summary>Gets the file the diagram was loaded from or saved to, or null for a new diagram.</summary>
    public string? FilePath { get; private set; }

    /// <summary>Gets the file name, or "Untitled diagram" for a new diagram.</summary>
    public string DisplayName => FilePath is null ? strings.Get(UntitledNameKey) : Path.GetFileName(FilePath);

    public async Task NewAsync()
    {
        if (!await ConfirmDiscardAsync())
        {
            return;
        }

        editor.NewDocument();
        SetFilePath(null);
    }

    public async Task OpenAsync()
    {
        if (!await ConfirmDiscardAsync())
        {
            return;
        }

        if (await PickAsync(picker.PickOpenPath) is not { } path)
        {
            return;
        }

        try
        {
            await LoadAsync(path);
        }
        catch (Exception exception) when (exception is DiagramFileException or IOException or UnauthorizedAccessException)
        {
            await dialogs.ShowErrorAsync(strings.Format(OpenFailedKey, Path.GetFileName(path)), exception.Message);
        }
    }

    /// <summary>Saves to the current file, or asks for one; returns false when cancelled or failed.</summary>
    public async Task<bool> SaveAsync()
    {
        pendingEdits.CommitAll();
        if (FilePath is { } current)
        {
            return await SaveToAsync(current, false);
        }

        return await SaveAsAsync();
    }

    /// <summary>Always asks where to save, then saves there and keeps editing that file; returns false when cancelled or failed.</summary>
    public async Task<bool> SaveAsAsync()
    {
        pendingEdits.CommitAll();
        if (await PickAsync(() => picker.PickSavePath(DisplayName)) is not { } path)
        {
            return false;
        }

        var isNewLocation = !string.Equals(path, FilePath, StringComparison.OrdinalIgnoreCase);
        return await SaveToAsync(path, isNewLocation);
    }

    /// <summary>Returns true when the diagram may be discarded, offering to save unsaved changes first.</summary>
    public async Task<bool> ConfirmDiscardAsync()
    {
        // Typing still in a label box counts as an unsaved change.
        pendingEdits.CommitAll();
        if (!editor.IsDirty)
        {
            return true;
        }

        return await dialogs.ShowSaveChangesAsync(DisplayName) switch
        {
            ShellSaveChoice.Save => await SaveAsync(),
            ShellSaveChoice.DontSave => true,
            _ => false,
        };
    }

    /// <summary>Loads a diagram without prompting; throws when the file cannot be read.</summary>
    public async Task LoadAsync(string path)
    {
        await using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileBufferSize, true))
        {
            await editor.LoadAsync(stream, CancellationToken.None);
        }

        SetFilePath(path);
    }

    // A dialog failure is shown instead of escaping the command, which would end the app.
    private async Task<string?> PickAsync(Func<string?> pick)
    {
        try
        {
            return pick();
        }
        catch (COMException exception)
        {
            await dialogs.ShowErrorAsync(strings.Get(FileDialogFailedKey), exception.Message);
            return null;
        }
    }

    private async Task<bool> SaveToAsync(string path, bool isNewLocation)
    {
        try
        {
            Write(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await dialogs.ShowErrorAsync(strings.Format(SaveFailedKey, Path.GetFileName(path)), exception.Message);
            return false;
        }

        SetFilePath(path);
        if (isNewLocation)
        {
            cloudNotice.WarnIfSynced(path);
        }

        return true;
    }

    // Written synchronously so no edit can slip in between serializing and MarkSaved.
    private void Write(string path)
    {
        var json = editor.Serialize();
        var tempPath = path + TempFileSuffix;
        try
        {
            WriteDurably(tempPath, fileEncoding.GetBytes(json));

            // Replacing only after the bytes reached the disk means a crash leaves either the old file or the new one, never a torn one.
            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }

        editor.MarkSaved();
    }

    private static void WriteDurably(string path, byte[] bytes)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, FileBufferSize);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private void SetFilePath(string? path)
    {
        FilePath = path;
        FilePathChanged?.Invoke(this, EventArgs.Empty);
    }
}
