using CGrapher.App.Common;
using CGrapher.Core.Serialization;

namespace CGrapher.App.Shell;

/// <summary>Open and save dialogs for .cgraph files, owned by the main window.</summary>
public sealed partial class ShellFilePicker
{
    private const string DiagramFileTypeKey = "ShellFileDialogDiagramType";
    private const int DiagramFilterIndex = 0;

    private readonly ShellWindowContext context;
    private readonly ShellFileDialogService fileDialogs;
    private readonly AppStrings strings;

    public ShellFilePicker(ShellWindowContext context, ShellFileDialogService fileDialogs, AppStrings strings)
    {
        this.context = context;
        this.fileDialogs = fileDialogs;
        this.strings = strings;
    }

    /// <summary>Returns the chosen diagram path, or null when the user cancels; dialog failures throw COMException.</summary>
    public string? PickOpenPath()
    {
        return fileDialogs.PickOpenPath(context.AppWindow.Id, ShellFileDialogPurpose.Diagram, DiagramFilters())?.Path;
    }

    /// <summary>Returns the path to save to, or null when the user cancels; dialog failures throw COMException.</summary>
    public string? PickSavePath(string suggestedName)
    {
        return fileDialogs.PickSavePath(context.AppWindow.Id, ShellFileDialogPurpose.Diagram, DiagramFilters(), DiagramFilterIndex, suggestedName)?.Path;
    }

    private ShellFileDialogFilter[] DiagramFilters()
    {
        return [new ShellFileDialogFilter(strings.Get(DiagramFileTypeKey), DiagramFileSerializer.FileExtension)];
    }
}
