using CGrapher.App.Shell;
using CGrapher.Core.Export;
using CGrapher.Core.Settings;

namespace CGrapher.App.Tests;

public sealed class ShellSettingsStoreTests : IDisposable
{
    // Under the test output folder rather than %TEMP%, so every run cleans up after itself.
    private readonly string folder = Path.Combine(AppContext.BaseDirectory, "settings-store-tests", Guid.NewGuid().ToString("N"));

    private string SettingsPath => Path.Combine(folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void RememberedExportOptionsSurviveARestart()
    {
        var pdf = ExportOptions.DefaultFor(ExportFormat.Pdf) with { Pdf = new ExportPdfOptions { PageSize = ExportPdfPageSize.A4, Title = "Plan" } };
        var first = CreateStore();
        first.Load();
        first.LoadExportPreferences().Remember(pdf);

        var restored = CreateStore().LoadExportPreferences();

        Assert.Equal(ExportFormat.Pdf, restored.LastFormat);
        Assert.Equal(pdf, restored.OptionsFor(ExportFormat.Pdf));
    }

    [Fact]
    public void ChangingEditorSettingsKeepsTheSavedExportOptions()
    {
        var png = ExportOptions.DefaultFor(ExportFormat.Png) with { Raster = new ExportRasterOptions { Scale = 3 } };
        var first = CreateStore();
        first.Load();
        first.LoadExportPreferences().Remember(png);

        var second = CreateStore();
        second.Load().Theme = EditorTheme.Dark;

        var third = CreateStore();
        Assert.Equal(EditorTheme.Dark, third.Load().Theme);
        Assert.Equal(png, third.LoadExportPreferences().OptionsFor(ExportFormat.Png));
    }

    [Fact]
    public void InvalidSavedExportOptionsFallBackToDefaultsWithoutLosingTheOthers()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(SettingsPath, """
            {
              "theme": "dark",
              "lastExportFormat": "jpeg",
              "exportOptions": [
                { "format": "jpeg", "raster": { "jpegQuality": 500 } },
                { "format": "svg", "svg": { "textMode": "outlines" } },
                42
              ]
            }
            """);

        var store = CreateStore();
        var preferences = store.LoadExportPreferences();

        Assert.Equal(EditorTheme.Dark, store.Load().Theme);
        Assert.Equal(ExportFormat.Jpeg, preferences.LastFormat);
        Assert.Equal(ExportOptions.DefaultFor(ExportFormat.Jpeg), preferences.OptionsFor(ExportFormat.Jpeg));
        Assert.Equal(ExportTextMode.Outlines, preferences.OptionsFor(ExportFormat.Svg).Svg.TextMode);
    }

    [Fact]
    public void WithoutAFileNothingIsPersisted()
    {
        var store = new ShellSettingsStore(new ShellSettingsFile(null), new ExportOptionsSerializer());

        store.Load().Theme = EditorTheme.Dark;
        store.LoadExportPreferences().Remember(ExportOptions.DefaultFor(ExportFormat.Gif));

        Assert.False(Directory.Exists(folder));
    }

    private ShellSettingsStore CreateStore() => new(new ShellSettingsFile(SettingsPath), new ExportOptionsSerializer());
}
