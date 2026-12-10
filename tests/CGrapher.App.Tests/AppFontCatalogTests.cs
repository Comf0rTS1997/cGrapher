using CGrapher.App.Common;
using CGrapher.Core.Model;

namespace CGrapher.App.Tests;

public sealed class AppFontCatalogTests
{
    [Fact]
    public void FamiliesAreSortedAndDeduplicatedIgnoringCaseWithTheDesignDefaultListed()
    {
        var catalog = new AppFontCatalog(() => ["Consolas", "arial", "Arial", "  ", "Segoe UI", "Bahnschrift"]);

        Assert.Equal(["arial", "Bahnschrift", "Consolas", "Segoe UI", DiagramTextMetrics.DefaultFontFamily], catalog.Families);
    }

    [Fact]
    public void AnInstalledDesignDefaultKeepsItsInstalledSpelling()
    {
        var catalog = new AppFontCatalog(() => ["segoe ui variable text", "Consolas"]);

        Assert.Equal(["Consolas", "segoe ui variable text"], catalog.Families);
        Assert.Equal(1, catalog.IndexOf(DiagramTextMetrics.DefaultFontFamily));
    }

    [Fact]
    public void IndexOfIgnoresCaseAndReportsUnlistedFamilies()
    {
        var catalog = new AppFontCatalog(() => ["Consolas", "Georgia"]);

        Assert.Equal(1, catalog.IndexOf("GEORGIA"));
        Assert.Equal(AppFontCatalog.NotListed, catalog.IndexOf("Not Installed"));
    }

    [Fact]
    public void InstalledFamiliesAreReadOnceAndOnlyWhenFirstNeeded()
    {
        var reads = 0;
        var catalog = new AppFontCatalog(() =>
        {
            reads++;
            return ["Consolas"];
        });

        Assert.Equal(0, reads);
        _ = catalog.Families;
        _ = catalog.IndexOf("Consolas");
        _ = catalog.Families;
        Assert.Equal(1, reads);
    }
}
