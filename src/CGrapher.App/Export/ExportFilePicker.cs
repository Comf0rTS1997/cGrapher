using CGrapher.App.Common;
using CGrapher.App.Shell;
using CGrapher.Core.Export;

namespace CGrapher.App.Export;

/// <summary>The save dialog of an export, offering only the chosen format's file type.</summary>
public sealed class ExportFilePicker
{
    private const string FileTypeKeyPrefix = "ExportFileType";
    private const int OnlyFilterIndex = 0;

    // Extensions other programs also use for the same formats, accepted when the user types them.
    private static readonly Dictionary<ExportFormat, string[]> aliases = new()
    {
        [ExportFormat.Jpeg] = [".jpeg"],
        [ExportFormat.Tiff] = [".tif"],
    };

    private readonly ShellWindowContext context;
    private readonly ShellFileDialogService fileDialogs;
    private readonly AppStrings strings;

    public ExportFilePicker(ShellWindowContext context, ShellFileDialogService fileDialogs, AppStrings strings)
    {
        this.context = context;
        this.fileDialogs = fileDialogs;
        this.strings = strings;
    }

    /// <summary>Returns the path to export to, or null when the user cancels; dialog failures throw COMException.</summary>
    public string? PickSavePath(ExportFormatInfo format, string suggestedFileName)
    {
        ArgumentNullException.ThrowIfNull(format);
        string[] extensions = [format.FileExtension, .. aliases.GetValueOrDefault(format.Format, [])];
        var filter = new ShellFileDialogFilter(strings.Get(FileTypeKeyPrefix + format.Format), extensions);
        return fileDialogs.PickSavePath(context.AppWindow.Id, ShellFileDialogPurpose.Export, new[] { filter }, OnlyFilterIndex, suggestedFileName)?.Path;
    }
}
