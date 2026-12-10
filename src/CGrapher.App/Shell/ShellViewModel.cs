using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.App.Export;
using CGrapher.Core.Editing;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Shell;

/// <summary>Title, app menu and command bar state of the main window.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private const string WindowTitleKey = "ShellWindowTitle";

    // Windows convention (Notepad, Paint): unsaved changes put an asterisk before the document name.
    private const string DirtyMarker = "*";

    private readonly DiagramEditor editor;
    private readonly EditorSettings settings;
    private readonly ShellDocumentService documents;
    private readonly ExportActivity exportActivity;
    private readonly PendingEditCoordinator pendingEdits;
    private readonly ShellDemoMode demoMode;
    private readonly AppStrings strings;
    private readonly RelayCommand[] editCommands;

    public ShellViewModel(
        DiagramEditor editor,
        EditorSettings settings,
        ShellDocumentService documents,
        ShellDialogService dialogs,
        ExportDialogService exportDialogs,
        ExportActivity exportActivity,
        PendingEditCoordinator pendingEdits,
        ShellDemoMode demoMode,
        AppStrings strings)
    {
        this.editor = editor;
        this.settings = settings;
        this.documents = documents;
        this.exportActivity = exportActivity;
        this.pendingEdits = pendingEdits;
        this.demoMode = demoMode;
        this.strings = strings;
        NewCommand = new AsyncRelayCommand(documents.NewAsync);
        OpenCommand = new AsyncRelayCommand(documents.OpenAsync);
        SaveCommand = new AsyncRelayCommand(documents.SaveAsync);
        SaveAsCommand = new AsyncRelayCommand(documents.SaveAsAsync);
        ExportCommand = new AsyncRelayCommand(exportDialogs.ShowAsync);
        SettingsCommand = new AsyncRelayCommand(dialogs.ShowSettingsAsync);
        AboutCommand = new AsyncRelayCommand(dialogs.ShowAboutAsync);
        ExitCommand = new AsyncRelayCommand(ExitAsync);
        DemoCommand = demoMode.EnterCommand;
        ExitDemoCommand = demoMode.ExitCommand;
        UndoCommand = EditCommand(editor.Undo, () => editor.CanUndo);
        RedoCommand = EditCommand(editor.Redo, () => editor.CanRedo);
        CutCommand = EditCommand(editor.Cut, () => editor.CanCopy);
        CopyCommand = EditCommand(editor.Copy, () => editor.CanCopy);
        PasteCommand = EditCommand(editor.Paste, () => editor.CanPaste);
        DuplicateCommand = EditCommand(editor.Duplicate, () => editor.CanCopy);
        DeleteCommand = EditCommand(editor.DeleteSelection, () => editor.SelectedIds.Count > 0);
        editCommands = [UndoCommand, RedoCommand, CutCommand, CopyCommand, PasteCommand, DuplicateCommand, DeleteCommand];
        editor.Changed += OnEditorChanged;
        documents.FilePathChanged += OnFilePathChanged;
        settings.PropertyChanged += OnSettingsChanged;
        demoMode.PropertyChanged += OnDemoModeChanged;
    }

    /// <summary>Raised once closing has been confirmed; the window then closes for real.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets the document name for the title bar, marked when it has unsaved changes.</summary>
    public string DocumentTitle => editor.IsDirty ? DirtyMarker + documents.DisplayName : documents.DisplayName;

    /// <summary>Gets the caption shown in the taskbar and task switcher.</summary>
    public string WindowTitle => strings.Format(WindowTitleKey, DocumentTitle);

    public bool IsPaneVisible
    {
        get => settings.PropertiesPaneVisible;
        set => settings.PropertiesPaneVisible = value;
    }

    /// <summary>Gets whether demo mode shows the diagram full screen and read-only.</summary>
    public bool IsDemoActive => demoMode.IsActive;

    public AsyncRelayCommand NewCommand { get; }

    public AsyncRelayCommand OpenCommand { get; }

    public AsyncRelayCommand SaveCommand { get; }

    public AsyncRelayCommand SaveAsCommand { get; }

    public AsyncRelayCommand ExportCommand { get; }

    public AsyncRelayCommand SettingsCommand { get; }

    public AsyncRelayCommand AboutCommand { get; }

    /// <summary>Gets the command that asks to save unsaved changes and then closes the window.</summary>
    public AsyncRelayCommand ExitCommand { get; }

    public RelayCommand UndoCommand { get; }

    public RelayCommand RedoCommand { get; }

    public RelayCommand CutCommand { get; }

    public RelayCommand CopyCommand { get; }

    public RelayCommand PasteCommand { get; }

    public RelayCommand DuplicateCommand { get; }

    public RelayCommand DeleteCommand { get; }

    /// <summary>Gets the command that shows the diagram full screen and read-only.</summary>
    public RelayCommand DemoCommand { get; }

    public RelayCommand ExitDemoCommand { get; }

    // Command bar clicks leave focus in a label box, so its typing is committed before the command acts on the document; demo mode never edits.
    private RelayCommand EditCommand(Action execute, Func<bool> canExecute) => new(
        () =>
        {
            pendingEdits.CommitAll();
            execute();
        },
        () => !demoMode.IsActive && canExecute());

    // Closing abandons an export still being written and waits until its temporary file is gone; the export dialog then also lets the save prompt replace it.
    private async Task ExitAsync()
    {
        await exportActivity.StopAsync();
        if (await documents.ConfirmDiscardAsync())
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnEditorChanged(object? sender, DiagramEditorChangedEventArgs args)
    {
        if (args.CommandsChanged || args.DocumentReplaced)
        {
            RaiseTitleChanged();
        }

        if (!args.CommandsChanged && !args.SelectionChanged)
        {
            return;
        }

        NotifyEditCommandsChanged();
    }

    private void OnFilePathChanged(object? sender, EventArgs args)
    {
        RaiseTitleChanged();
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(EditorSettings.PropertiesPaneVisible))
        {
            OnPropertyChanged(nameof(IsPaneVisible));
        }
    }

    private void OnDemoModeChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(ShellDemoMode.IsActive))
        {
            return;
        }

        OnPropertyChanged(nameof(IsDemoActive));
        NotifyEditCommandsChanged();
    }

    private void NotifyEditCommandsChanged()
    {
        foreach (var command in editCommands)
        {
            command.NotifyCanExecuteChanged();
        }
    }

    private void RaiseTitleChanged()
    {
        OnPropertyChanged(nameof(DocumentTitle));
        OnPropertyChanged(nameof(WindowTitle));
    }
}
