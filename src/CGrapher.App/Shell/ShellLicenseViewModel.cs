using CGrapher.App.Common;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Shell;

/// <summary>Licence viewer state: the text of a licence file bundled next to the app, or why it could not be read.</summary>
public sealed partial class ShellLicenseViewModel : ObservableObject
{
    private const string ReadFailedKey = "ShellLicenseReadFailed";

    // The build copies both files from the repository root into the app folder.
    private static readonly Dictionary<ShellLicenseDocument, (string FileName, string TitleKey)> documents = new()
    {
        [ShellLicenseDocument.License] = ("LICENSE", "ShellLicenseTitle"),
        [ShellLicenseDocument.ThirdPartyNotices] = ("THIRD-PARTY-NOTICES.txt", "ShellNoticesTitle"),
    };

    private readonly AppStrings strings;

    public ShellLicenseViewModel(AppStrings strings)
    {
        this.strings = strings;
        Title = string.Empty;
        Text = string.Empty;
        ErrorTitle = string.Empty;
        ErrorMessage = string.Empty;
    }

    /// <summary>Gets the dialog title of the loaded document.</summary>
    [ObservableProperty]
    public partial string Title { get; private set; }

    [ObservableProperty]
    public partial string Text { get; private set; }

    [ObservableProperty]
    public partial bool HasText { get; private set; }

    [ObservableProperty]
    public partial bool HasError { get; private set; }

    [ObservableProperty]
    public partial string ErrorTitle { get; private set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; private set; }

    /// <summary>Reads the document from the app folder; a missing or unreadable file shows as an error instead of failing.</summary>
    public async Task LoadAsync(ShellLicenseDocument document)
    {
        var (fileName, titleKey) = documents[document];
        Title = strings.Get(titleKey);
        try
        {
            var text = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, fileName));
            Show(text, string.Empty, string.Empty);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Show(string.Empty, strings.Format(ReadFailedKey, fileName), exception.Message);
        }
    }

    private void Show(string text, string errorTitle, string errorMessage)
    {
        Text = text;
        ErrorTitle = errorTitle;
        ErrorMessage = errorMessage;
        HasError = errorTitle.Length > 0;
        HasText = !HasError;
    }
}
