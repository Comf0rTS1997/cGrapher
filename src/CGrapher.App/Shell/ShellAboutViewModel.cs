using CGrapher.App.Common;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Shell;

/// <summary>About dialog data.</summary>
public sealed partial class ShellAboutViewModel
{
    private const int VersionFieldCount = 3;
    private const string VersionKey = "ShellAboutVersion";

    public ShellAboutViewModel(AppStrings strings)
    {
        var version = typeof(ShellAboutViewModel).Assembly.GetName().Version
            ?? throw new InvalidOperationException("The app assembly has no version.");
        VersionText = strings.Format(VersionKey, version.ToString(VersionFieldCount));
        ViewLicenseCommand = new RelayCommand(() => RequestDocument(ShellLicenseDocument.License));
        ViewNoticesCommand = new RelayCommand(() => RequestDocument(ShellLicenseDocument.ThirdPartyNotices));
    }

    /// <summary>Raised when the user asks to read the licence or the third-party notices.</summary>
    public event EventHandler<ShellLicenseDocument>? DocumentRequested;

    /// <summary>Gets the app version line, for example "Version 0.1.0".</summary>
    public string VersionText { get; }

    public RelayCommand ViewLicenseCommand { get; }

    public RelayCommand ViewNoticesCommand { get; }

    private void RequestDocument(ShellLicenseDocument document)
    {
        DocumentRequested?.Invoke(this, document);
    }
}
