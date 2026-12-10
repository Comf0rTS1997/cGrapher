using CGrapher.App.Common;
using CGrapher.App.Shell;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;

namespace CGrapher.App.Tests;

public sealed class ShellSettingsFontViewModelTests
{
    private readonly EditorSettings settings = new();
    private readonly AppFontCatalog catalog = new(() => ["Consolas", "Georgia"]);

    [Fact]
    public void ThePickerShowsAndChangesTheDefaultFamily()
    {
        var font = new ShellSettingsFontViewModel(settings, catalog);
        var changed = new List<string?>();
        font.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        Assert.Equal(catalog.IndexOf(DiagramTextMetrics.DefaultFontFamily), font.FamilyIndex);

        font.FamilyIndex = catalog.IndexOf("Georgia");

        Assert.Equal("Georgia", settings.DefaultFontFamily);
        Assert.Contains(nameof(ShellSettingsFontViewModel.FamilyIndex), changed);
    }

    [Fact]
    public void ASavedFamilyThatIsNotInstalledShowsAsThePlaceholder()
    {
        settings.DefaultFontFamily = "Not Installed";
        var font = new ShellSettingsFontViewModel(settings, catalog);

        font.FamilyIndex = AppFontCatalog.NotListed;

        Assert.Equal(AppFontCatalog.NotListed, font.FamilyIndex);
        Assert.Equal("Not Installed", font.FamilyPlaceholder);
        Assert.Equal("Not Installed", settings.DefaultFontFamily);
    }

    [Fact]
    public void TheSizeBoxSetsAClampedDefaultSizeAndIgnoresAClearedBox()
    {
        var font = new ShellSettingsFontViewModel(settings, catalog);
        var changed = new List<string?>();
        font.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        font.FontSize = 18;
        Assert.Equal(18, settings.DefaultFontSize);

        font.FontSize = 100;
        Assert.Equal(EditorSettings.MaxFontSize, settings.DefaultFontSize);

        changed.Clear();
        font.FontSize = double.NaN;
        Assert.Equal(EditorSettings.MaxFontSize, font.FontSize);
        Assert.Equal([nameof(ShellSettingsFontViewModel.FontSize)], changed);
    }
}
