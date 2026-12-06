using System.Runtime.InteropServices;
using Microsoft.UI;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;

namespace CGrapher.App.Shell;

/// <summary>Classic Win32 open and save dialogs, which send no picker telemetry and add nothing to Recent items; failures other than cancelling throw <see cref="COMException"/>.</summary>
public sealed class ShellFileDialogService
{
    // HRESULT_FROM_WIN32(ERROR_CANCELLED), which Show reports when the user dismisses the dialog.
    private const int CancelledHResult = unchecked((int)0x800704C7);

    private const FILEOPENDIALOGOPTIONS CommonOptions =
        FILEOPENDIALOGOPTIONS.FOS_FORCEFILESYSTEM
        | FILEOPENDIALOGOPTIONS.FOS_DONTADDTORECENT
        | FILEOPENDIALOGOPTIONS.FOS_PATHMUSTEXIST
        | FILEOPENDIALOGOPTIONS.FOS_NOCHANGEDIR;

    private const FILEOPENDIALOGOPTIONS OpenOptions = CommonOptions | FILEOPENDIALOGOPTIONS.FOS_FILEMUSTEXIST;

    private const FILEOPENDIALOGOPTIONS SaveOptions =
        CommonOptions
        | FILEOPENDIALOGOPTIONS.FOS_OVERWRITEPROMPT
        | FILEOPENDIALOGOPTIONS.FOS_STRICTFILETYPES
        | FILEOPENDIALOGOPTIONS.FOS_NOREADONLYRETURN;

    // Fixed per purpose so Windows remembers each purpose's last folder separately.
    private static readonly Guid diagramClientId = new("1F7B9006-1DD8-40C3-86CF-C8BB236AFA2D");
    private static readonly Guid imageClientId = new("C74D0CD5-185A-4364-B48D-2016044707B6");
    private static readonly Guid exportClientId = new("F2665B4B-8DB9-4E0B-8B46-9980309269DD");

    /// <summary>Shows an Open dialog over the owner window; returns null when the user cancels.</summary>
    public ShellFileDialogResult? PickOpenPath(WindowId owner, ShellFileDialogPurpose purpose, IReadOnlyList<ShellFileDialogFilter> filters)
    {
        ValidateFilters(filters);
        var dialog = (IFileDialog)new FileOpenDialog();
        try
        {
            Configure(dialog, purpose, filters, OpenOptions);
            return Show(dialog, owner);
        }
        finally
        {
            Marshal.FinalReleaseComObject(dialog);
        }
    }

    /// <summary>Shows a modal Save dialog in the purpose's remembered folder, prompting before overwriting; the path always ends in a filter's extension (the selected filter's when none is typed), or is null when cancelled.</summary>
    public ShellFileDialogResult? PickSavePath(
        WindowId owner,
        ShellFileDialogPurpose purpose,
        IReadOnlyList<ShellFileDialogFilter> filters,
        int selectedFilterIndex,
        string suggestedFileName)
    {
        ValidateFilters(filters);
        ArgumentOutOfRangeException.ThrowIfNegative(selectedFilterIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(selectedFilterIndex, filters.Count);
        ArgumentNullException.ThrowIfNull(suggestedFileName);
        var dialog = (IFileDialog)new FileSaveDialog();
        try
        {
            Configure(dialog, purpose, filters, SaveOptions);
            dialog.SetFileTypeIndex((uint)selectedFilterIndex + 1);
            dialog.SetDefaultExtension(filters[selectedFilterIndex].DefaultExtension);
            dialog.SetFileName(suggestedFileName);
            return Show(dialog, owner);
        }
        finally
        {
            Marshal.FinalReleaseComObject(dialog);
        }
    }

    private static void ValidateFilters(IReadOnlyList<ShellFileDialogFilter> filters)
    {
        ArgumentNullException.ThrowIfNull(filters);
        if (filters.Count == 0)
        {
            throw new ArgumentException("A file dialog needs at least one filter.", nameof(filters));
        }
    }

    private static void Configure(IFileDialog dialog, ShellFileDialogPurpose purpose, IReadOnlyList<ShellFileDialogFilter> filters, FILEOPENDIALOGOPTIONS options)
    {
        // The client id must come first: it selects which remembered state the other settings apply to.
        dialog.SetClientGuid(ClientIdFor(purpose));
        dialog.GetOptions(out var defaults);
        dialog.SetOptions(defaults | options);
        SetDefaultFolder(dialog);
        SetFileTypes(dialog, filters);
    }

    private static Guid ClientIdFor(ShellFileDialogPurpose purpose) => purpose switch
    {
        ShellFileDialogPurpose.Diagram => diagramClientId,
        ShellFileDialogPurpose.Image => imageClientId,
        ShellFileDialogPurpose.Export => exportClientId,
        _ => throw new ArgumentOutOfRangeException(nameof(purpose), purpose, "Unknown file dialog purpose."),
    };

    // Used only until the purpose has a remembered folder; the profile root is never redirected to OneDrive, unlike Documents and Pictures.
    private static void SetDefaultFolder(IFileDialog dialog)
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        PInvoke.SHCreateItemFromParsingName<IShellItem>(profile, null, out var folder).ThrowOnFailure();
        try
        {
            dialog.SetDefaultFolder(folder);
        }
        finally
        {
            Marshal.FinalReleaseComObject(folder);
        }
    }

    private static unsafe void SetFileTypes(IFileDialog dialog, IReadOnlyList<ShellFileDialogFilter> filters)
    {
        // The dialog copies the specs, so the native strings only have to outlive this call.
        var strings = new List<nint>(filters.Count * 2);
        try
        {
            var specs = new COMDLG_FILTERSPEC[filters.Count];
            for (var index = 0; index < filters.Count; index++)
            {
                specs[index].pszName = NativeString(filters[index].Name, strings);
                specs[index].pszSpec = NativeString(filters[index].Pattern, strings);
            }

            dialog.SetFileTypes(specs);
        }
        finally
        {
            strings.ForEach(Marshal.FreeCoTaskMem);
        }
    }

    private static unsafe PCWSTR NativeString(string text, List<nint> allocations)
    {
        var pointer = Marshal.StringToCoTaskMemUni(text);
        allocations.Add(pointer);
        return new PCWSTR((char*)pointer);
    }

    private static ShellFileDialogResult? Show(IFileDialog dialog, WindowId owner)
    {
        try
        {
            dialog.Show(new HWND(Win32Interop.GetWindowFromWindowId(owner)));
        }
        catch (COMException exception) when (exception.HResult == CancelledHResult)
        {
            return null;
        }

        dialog.GetFileTypeIndex(out var oneBasedFilterIndex);
        return new ShellFileDialogResult(ResultPath(dialog), (int)oneBasedFilterIndex - 1);
    }

    private static unsafe string ResultPath(IFileDialog dialog)
    {
        dialog.GetResult(out var item);
        try
        {
            item.GetDisplayName(SIGDN.SIGDN_FILESYSPATH, out var path);
            try
            {
                return path.ToString();
            }
            finally
            {
                Marshal.FreeCoTaskMem((nint)path.Value);
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(item);
        }
    }
}
