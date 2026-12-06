using CGrapher.App.Export;
using CGrapher.Core.Export;

namespace CGrapher.App.Tests;

public sealed class ExportPreferencesTests
{
    [Fact]
    public void UnrememberedFormatsUseTheirDefaults()
    {
        var preferences = new ExportPreferences();

        Assert.Equal(ExportFormat.Png, preferences.LastFormat);
        Assert.Equal(ExportOptions.DefaultFor(ExportFormat.Pdf), preferences.OptionsFor(ExportFormat.Pdf));
    }

    [Fact]
    public void RememberKeepsTheOptionsPerFormatAndAnnouncesTheChange()
    {
        var preferences = new ExportPreferences();
        var changes = 0;
        preferences.Changed += (_, _) => changes++;
        var jpeg = ExportOptions.DefaultFor(ExportFormat.Jpeg) with { Raster = new ExportRasterOptions { JpegQuality = 70 } };

        preferences.Remember(jpeg);

        Assert.Equal(1, changes);
        Assert.Equal(ExportFormat.Jpeg, preferences.LastFormat);
        Assert.Equal(jpeg, preferences.OptionsFor(ExportFormat.Jpeg));
        Assert.Equal(ExportOptions.DefaultFor(ExportFormat.Png), preferences.OptionsFor(ExportFormat.Png));
    }

    [Fact]
    public void RememberRejectsInvalidOptions()
    {
        var preferences = new ExportPreferences();
        var transparentJpeg = ExportOptions.DefaultFor(ExportFormat.Jpeg) with
        {
            Common = new ExportCommonOptions { Background = ExportBackground.Of(ExportBackgroundKind.Transparent) },
        };

        Assert.Throws<ExportException>(() => preferences.Remember(transparentJpeg));
    }

    [Fact]
    public void RestorePutsSavedOptionsBackWithoutAnnouncingAChange()
    {
        var preferences = new ExportPreferences();
        var changes = 0;
        preferences.Changed += (_, _) => changes++;
        var svg = ExportOptions.DefaultFor(ExportFormat.Svg) with { Svg = new ExportSvgOptions { TextMode = ExportTextMode.Outlines } };

        preferences.Restore(ExportFormat.Svg, [svg]);

        Assert.Equal(0, changes);
        Assert.Equal(ExportFormat.Svg, preferences.LastFormat);
        Assert.Equal(svg, preferences.OptionsFor(ExportFormat.Svg));
    }

    [Fact]
    public void RestoreIgnoresAnUnknownLastFormat()
    {
        var preferences = new ExportPreferences();

        preferences.Restore((ExportFormat)99, []);

        Assert.Equal(ExportFormat.Png, preferences.LastFormat);
    }
}
