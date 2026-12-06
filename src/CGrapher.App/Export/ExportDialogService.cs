using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.App.Shell;
using CGrapher.Core.Export;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Export;

/// <summary>Opens the export dialog; its Export button keeps the dialog open while the file is written and closes it once done.</summary>
public sealed class ExportDialogService
{
    private const string TitleKey = "ExportDialogTitle";
    private const string ExportKey = "ExportDialogExportButton";
    private const string CancelKey = "ShellDialogCancel";

    // ContentDialog's template limits its size with these theme resources.
    private const string ContentDialogMaxWidthKey = "ContentDialogMaxWidth";
    private const string ContentDialogMaxHeightKey = "ContentDialogMaxHeight";

    private readonly ShellDialogService dialogs;
    private readonly ExportDialogContent content;
    private readonly ExportDialogViewModel viewModel;
    private readonly PendingEditCoordinator pendingEdits;
    private readonly ExportActivity activity;
    private readonly AppStrings strings;
    private ContentDialog? dialog;

    public ExportDialogService(
        ShellDialogService dialogs,
        ExportDialogContent content,
        ExportDialogViewModel viewModel,
        PendingEditCoordinator pendingEdits,
        ExportActivity activity,
        AppStrings strings)
    {
        this.dialogs = dialogs;
        this.content = content;
        this.viewModel = viewModel;
        this.pendingEdits = pendingEdits;
        this.activity = activity;
        this.strings = strings;
    }

    /// <summary>Shows the dialog with the format used last.</summary>
    public Task ShowAsync() => ShowAsync(null);

    /// <summary>Shows the dialog with the format selected, or the format used last when it is null.</summary>
    public async Task ShowAsync(ExportFormat? format)
    {
        // Typing still in a label box belongs in the export.
        pendingEdits.CommitAll();
        viewModel.Open(format);
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        try
        {
            await dialogs.ShowCustomAsync(strings.Get(TitleKey), content, Configure);
        }
        finally
        {
            viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            dialog = null;
            viewModel.Close();
        }
    }

    private void Configure(ContentDialog created)
    {
        dialog = created;
        created.Resources[ContentDialogMaxWidthKey] = content.DialogMaxWidth;
        created.Resources[ContentDialogMaxHeightKey] = content.DialogMaxHeight;
        created.PrimaryButtonText = strings.Get(ExportKey);
        created.CloseButtonText = strings.Get(CancelKey);
        created.DefaultButton = ContentDialogButton.Primary;
        created.IsPrimaryButtonEnabled = viewModel.CanExport;
        created.PrimaryButtonClick += OnPrimaryButtonClick;
        created.Closing += OnClosing;
    }

    // The dialog stays open while the file is written; it closes on success and shows the problem otherwise.
    private async void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        args.Cancel = true;
        try
        {
            if (await viewModel.ExportAsync())
            {
                sender.Hide();
            }
        }
        catch (Exception exception)
        {
            // Nothing may escape an event handler, so an unexpected failure is reported like any other.
            viewModel.ReportFailure(exception);
        }
    }

    // The dialog shows the progress, so it stays open while the file is written; closing the app stops the write first, which lets it close.
    private void OnClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        if (activity.IsRunning)
        {
            args.Cancel = true;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (dialog is not null && (string.IsNullOrEmpty(args.PropertyName) || args.PropertyName == nameof(ExportDialogViewModel.CanExport)))
        {
            dialog.IsPrimaryButtonEnabled = viewModel.CanExport;
        }
    }
}
