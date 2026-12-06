using System.Diagnostics;
using System.Runtime.InteropServices;
using CGrapher.App.Common;
using CGrapher.App.Shell;
using CGrapher.Core.Export;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace CGrapher.App.Export;

/// <summary>State of the export dialog: the chosen format and its options, the live size estimate and preview, and the export itself.</summary>
public sealed partial class ExportDialogViewModel : ObservableObject
{
    private const string FormatNameKeyPrefix = "ExportFormat";
    private const string FormatDescriptionKeySuffix = "Description";
    private const string SucceededKey = "ExportSucceeded";
    private const string FailedKey = "ExportFailed";
    private const string FileDialogFailedKey = "ShellFileDialogFailedTitle";
    private const string ProblemSeparator = " ";
    private const int NoSelection = -1;

    // Long enough to skip intermediate values while a slider is dragged or a number typed, short enough to feel live.
    private static readonly TimeSpan previewDelay = TimeSpan.FromMilliseconds(150);

    private readonly ExportService exports;
    private readonly ExportPreferences preferences;
    private readonly ExportFilePicker filePicker;
    private readonly ExportPreviewRenderer previewRenderer;
    private readonly ExportProblemText problemText;
    private readonly ShellDocumentService documents;
    private readonly ShellFileDialogCloudNotice cloudNotice;
    private readonly AppNotificationService notifications;
    private readonly AppStrings strings;
    private readonly DispatcherQueueTimer previewTimer;
    private readonly Dictionary<ExportFormat, ExportOptions> drafts = [];
    private readonly Dictionary<ExportScope, ContentArea> contentAreas = [];
    private ExportOptions options = ExportOptions.DefaultFor(ExportFormat.Png);
    private DialogProblem? problem;
    private string? failure;
    private string? exportPath;
    private bool hasSelection;
    private bool isExporting;
    private ImageSource? previewSource;
    private string estimateText = string.Empty;

    public ExportDialogViewModel(
        ExportService exports,
        ExportPreferences preferences,
        ExportFilePicker filePicker,
        ExportPreviewRenderer previewRenderer,
        ExportProblemText problemText,
        ShellDocumentService documents,
        ShellFileDialogCloudNotice cloudNotice,
        AppNotificationService notifications,
        AppStrings strings)
    {
        this.exports = exports;
        this.preferences = preferences;
        this.filePicker = filePicker;
        this.previewRenderer = previewRenderer;
        this.problemText = problemText;
        this.documents = documents;
        this.cloudNotice = cloudNotice;
        this.notifications = notifications;
        this.strings = strings;
        Formats = ExportFormats.All.Select(CreateFormatItem).ToArray();
        ResetCommand = new RelayCommand(Reset, () => !isExporting);
        previewTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        previewTimer.Interval = previewDelay;
        previewTimer.IsRepeating = false;
        previewTimer.Tick += OnPreviewTimerTick;
    }

    public IReadOnlyList<ExportFormatItem> Formats { get; }

    public RelayCommand ResetCommand { get; }

    /// <summary>Gets or sets the selected format's position, which is its enum value because the list follows <see cref="ExportFormats.All"/>.</summary>
    public int FormatIndex
    {
        get => (int)options.Format;
        set
        {
            if (value == NoSelection || value >= Formats.Count || Formats[value].Format == options.Format)
            {
                return;
            }

            drafts[options.Format] = options;
            var format = Formats[value].Format;
            Load(drafts.TryGetValue(format, out var draft) ? draft : preferences.OptionsFor(format));
        }
    }

    public bool IsRaster => options.FormatInfo.IsRaster;

    public bool IsJpeg => options.Format == ExportFormat.Jpeg;

    public bool IsGif => options.Format == ExportFormat.Gif;

    public bool IsSvg => options.Format == ExportFormat.Svg;

    public bool IsPdf => options.Format == ExportFormat.Pdf;

    public bool SupportsTransparency => options.FormatInfo.SupportsTransparency;

    /// <summary>Gets the document name, which the PDF title falls back to.</summary>
    public string DocumentName => ExportFileNames.DocumentName(documents.DisplayName);

    public string EstimateText => estimateText;

    public string ProblemMessage => problem?.Message ?? string.Empty;

    public bool IsProblemOpen => problem is not null;

    public InfoBarSeverity ProblemSeverity => problem?.Severity ?? InfoBarSeverity.Informational;

    public ImageSource? PreviewSource
    {
        get => previewSource;
        private set
        {
            var previous = previewSource;
            if (SetProperty(ref previewSource, value) && previous is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }

    public bool IsExporting => isExporting;

    public bool IsIdle => !isExporting;

    public bool CanExport => !isExporting && problem is not { Blocks: true };

    /// <summary>Prepares the dialog for one opening with the remembered options of the format, or of the format used last.</summary>
    public void Open(ExportFormat? format)
    {
        drafts.Clear();
        contentAreas.Clear();
        failure = null;
        hasSelection = exports.HasSelection;
        StartPreviews();
        Load(preferences.OptionsFor(format ?? preferences.LastFormat));
    }

    /// <summary>Stops and frees the preview once the dialog has closed.</summary>
    public void Close()
    {
        StopPreviews();
        drafts.Clear();
        contentAreas.Clear();
    }

    /// <summary>Asks where to save and writes the file; returns true when the export finished, so the dialog can close.</summary>
    public async Task<bool> ExportAsync()
    {
        if (!CanExport)
        {
            return false;
        }

        var chosen = options;
        if (PickPath(chosen) is not { } path)
        {
            return false;
        }

        exportPath = path;
        SetExporting(true);
        try
        {
            var scene = exports.BuildScene(chosen);
            await exports.WriteAsync(scene, chosen, DocumentName, path);
        }
        catch (OperationCanceledException)
        {
            // Only closing the app cancels an export, and its temporary file is already gone.
            return false;
        }
        catch (Exception exception) when (exception is ExportException or IOException or UnauthorizedAccessException or COMException)
        {
            ReportFailure(exception);
            return false;
        }
        finally
        {
            SetExporting(false);
        }

        preferences.Remember(chosen);
        notifications.ShowSuccess(strings.Format(SucceededKey, Path.GetFileName(path)));
        cloudNotice.WarnIfSynced(path);
        return true;
    }

    /// <summary>Shows why the export failed, in the dialog and in the notification bar.</summary>
    public void ReportFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Trace.TraceError($"Export failed: {exception}");
        var name = exportPath is null ? DocumentName : Path.GetFileName(exportPath);
        var reason = exception is ExportException export ? problemText.Describe(export.Details) : exception.Message;
        failure = strings.Format(FailedKey, name, reason);
        notifications.ShowError(failure);
        Refresh();
    }

    private ExportFormatItem CreateFormatItem(ExportFormatInfo info)
    {
        var key = FormatNameKeyPrefix + info.Format;
        return new ExportFormatItem(info.Format, strings.Get(key), strings.Get(key + FormatDescriptionKeySuffix));
    }

    private string? PickPath(ExportOptions chosen)
    {
        try
        {
            return filePicker.PickSavePath(chosen.FormatInfo, ExportFileNames.Suggested(documents.DisplayName, chosen.FormatInfo));
        }
        catch (COMException exception)
        {
            // A second dialog would close this one, so the failure is shown inside it.
            failure = strings.Get(FileDialogFailedKey) + ProblemSeparator + exception.Message;
            Refresh();
            return null;
        }
    }

    private void SetExporting(bool exporting)
    {
        isExporting = exporting;
        ResetCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsExporting));
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(CanExport));
    }

    private void Reset()
    {
        Load(ExportOptions.DefaultFor(options.Format));
    }

    // The Selection scope needs a selection, so without one the export covers the whole diagram.
    private void Load(ExportOptions loaded)
    {
        var scope = hasSelection ? loaded.Common.Scope : ExportScope.WholeDiagram;
        options = loaded with { Common = loaded.Common with { Scope = scope } };
        customScale = !ExportRasterOptions.ScalePresets.Contains(options.Raster.Scale);
        customDpi = !ExportRasterOptions.DpiPresets.Contains(options.Raster.Dpi);
        failure = null;
        Refresh();
    }

    private void Update(ExportOptions changed)
    {
        options = changed;
        failure = null;
        Refresh();
    }

    // Every option feeds the estimate, the problem bar and the preview, so the whole view refreshes at once.
    private void Refresh()
    {
        Evaluate();
        OnPropertyChanged(string.Empty);
        SchedulePreview();
    }

    private readonly record struct DialogProblem(string Message, InfoBarSeverity Severity, bool Blocks);

    /// <summary>Where the scope's content lies, or why it cannot be exported.</summary>
    private readonly record struct ContentArea(ExportScene? Scene, string? Error);
}
