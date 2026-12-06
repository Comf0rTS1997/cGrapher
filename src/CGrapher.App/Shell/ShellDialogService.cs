using CGrapher.App.Common;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Shell;

/// <summary>Shows the shell's ContentDialogs one at a time, themed like the window content.</summary>
public sealed partial class ShellDialogService
{
    private const string DialogStyleKey = "DefaultContentDialogStyle";
    private const string SettingsTitleKey = "ShellSettingsTitle";
    private const string AboutTitleKey = "ShellAboutTitle";
    private const string SaveChangesTitleKey = "ShellSaveChangesTitle";
    private const string SaveChangesMessageKey = "ShellSaveChangesMessage";
    private const string CloseKey = "ShellDialogClose";
    private const string OkKey = "ShellDialogOk";
    private const string SaveKey = "ShellDialogSave";
    private const string DontSaveKey = "ShellDialogDontSave";
    private const string CancelKey = "ShellDialogCancel";
    private const string BackKey = "ShellDialogBack";

    // ContentDialog's template limits its size with these theme resources.
    private const string ContentDialogMaxWidthKey = "ContentDialogMaxWidth";
    private const string ContentDialogMaxHeightKey = "ContentDialogMaxHeight";

    private readonly ShellWindowContext context;
    private readonly ShellThemeService theme;
    private readonly AppStrings strings;
    private readonly ShellSettingsDialogContent settingsContent;
    private readonly ShellAboutDialogContent aboutContent;
    private readonly ShellLicenseDialogContent licenseContent;

    // One settings, about and licence content live for the whole app, so their bindings never pile up; each must leave its last dialog first.
    private readonly Dictionary<UIElement, ContentDialog> contentHosts = [];
    private ContentDialog? openDialog;
    private Task<ContentDialogResult>? openDialogResult;

    public ShellDialogService(
        ShellWindowContext context,
        ShellThemeService theme,
        AppStrings strings,
        ShellSettingsDialogContent settingsContent,
        ShellAboutDialogContent aboutContent,
        ShellLicenseDialogContent licenseContent)
    {
        this.context = context;
        this.theme = theme;
        this.strings = strings;
        this.settingsContent = settingsContent;
        this.aboutContent = aboutContent;
        this.licenseContent = licenseContent;
        theme.ActualThemeChanged += OnActualThemeChanged;
        aboutContent.ViewModel.DocumentRequested += OnLicenseDocumentRequested;
    }

    /// <summary>Raised when a dialog has finished opening.</summary>
    public event EventHandler? DialogOpened;

    public async Task ShowSettingsAsync()
    {
        var dialog = CreateDialog(strings.Get(SettingsTitleKey), settingsContent);
        dialog.CloseButtonText = strings.Get(CloseKey);
        dialog.DefaultButton = ContentDialogButton.Close;
        await ShowAsync(dialog);
    }

    public async Task ShowAboutAsync()
    {
        var dialog = CreateDialog(strings.Get(AboutTitleKey), aboutContent);
        dialog.CloseButtonText = strings.Get(OkKey);
        dialog.DefaultButton = ContentDialogButton.Close;
        await ShowAsync(dialog);
    }

    /// <summary>Shows a licence file bundled with the app; Back returns to the About dialog.</summary>
    public async Task ShowLicenseAsync(ShellLicenseDocument document)
    {
        var viewModel = licenseContent.ViewModel;
        await viewModel.LoadAsync(document);
        var dialog = CreateDialog(viewModel.Title, licenseContent);
        dialog.Resources[ContentDialogMaxWidthKey] = licenseContent.DialogMaxWidth;
        dialog.Resources[ContentDialogMaxHeightKey] = licenseContent.DialogMaxHeight;
        dialog.SecondaryButtonText = strings.Get(BackKey);
        dialog.CloseButtonText = strings.Get(CloseKey);
        dialog.DefaultButton = ContentDialogButton.Close;

        // Only the Back button reopens About; a dialog dismissed by a newer request stays closed.
        if (await ShowAsync(dialog) == ContentDialogResult.Secondary)
        {
            await ShowAboutAsync();
        }
    }

    /// <summary>Asks whether to save the named document before it is discarded.</summary>
    public async Task<ShellSaveChoice> ShowSaveChangesAsync(string documentName)
    {
        var dialog = CreateDialog(strings.Get(SaveChangesTitleKey), strings.Format(SaveChangesMessageKey, documentName));
        dialog.PrimaryButtonText = strings.Get(SaveKey);
        dialog.SecondaryButtonText = strings.Get(DontSaveKey);
        dialog.CloseButtonText = strings.Get(CancelKey);
        dialog.DefaultButton = ContentDialogButton.Primary;
        return await ShowAsync(dialog) switch
        {
            ContentDialogResult.Primary => ShellSaveChoice.Save,
            ContentDialogResult.Secondary => ShellSaveChoice.DontSave,
            _ => ShellSaveChoice.Cancel,
        };
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        var dialog = CreateDialog(title, message);
        dialog.CloseButtonText = strings.Get(OkKey);
        dialog.DefaultButton = ContentDialogButton.Close;
        await ShowAsync(dialog);
    }

    /// <summary>Shows a dialog whose buttons and size the caller sets up, such as the export dialog that stays open while it works.</summary>
    public async Task<ContentDialogResult> ShowCustomAsync(string title, UIElement content, Action<ContentDialog> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var dialog = CreateDialog(title, content);
        configure(dialog);
        return await ShowAsync(dialog);
    }

    private ContentDialog CreateDialog(string title, object content)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Style = (Style)Application.Current.Resources[DialogStyleKey],
        };

        if (content is UIElement element)
        {
            if (contentHosts.Remove(element, out var previousHost))
            {
                previousHost.Content = null;
            }

            contentHosts[element] = dialog;
        }

        dialog.Content = content;
        return dialog;
    }

    private async Task<ContentDialogResult> ShowAsync(ContentDialog dialog)
    {
        await DismissOpenDialogAsync();
        dialog.XamlRoot = context.XamlRoot;

        // Dialogs live in a popup that does not inherit the window content's requested theme.
        dialog.RequestedTheme = theme.ActualTheme;
        dialog.Opened += OnDialogOpened;
        var result = dialog.ShowAsync().AsTask();
        openDialog = dialog;
        openDialogResult = result;
        try
        {
            return await result;
        }
        finally
        {
            if (ReferenceEquals(openDialog, dialog))
            {
                openDialog = null;
                openDialogResult = null;
            }
        }
    }

    // Only one ContentDialog may be open per window, so a newer request (such as closing the app) dismisses the current one.
    private async Task DismissOpenDialogAsync()
    {
        if (openDialog is null || openDialogResult is null)
        {
            return;
        }

        var result = openDialogResult;
        openDialog.Hide();
        await result;
    }

    private void OnDialogOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        sender.Opened -= OnDialogOpened;
        DialogOpened?.Invoke(this, EventArgs.Empty);
    }

    // Only one ContentDialog can be open, so the licence dialog takes the About dialog's place.
    private async void OnLicenseDocumentRequested(object? sender, ShellLicenseDocument document)
    {
        await ShowLicenseAsync(document);
    }

    private void OnActualThemeChanged(object? sender, EventArgs args)
    {
        if (openDialog is not null)
        {
            openDialog.RequestedTheme = theme.ActualTheme;
        }
    }
}
