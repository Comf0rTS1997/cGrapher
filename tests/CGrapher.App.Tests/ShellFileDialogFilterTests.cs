using CGrapher.App.Shell;

namespace CGrapher.App.Tests;

public sealed class ShellFileDialogFilterTests
{
    [Fact]
    public void PatternListsEveryExtensionAsAWildcard()
    {
        var filter = new ShellFileDialogFilter("Images", ".png", ".jpg", ".svg");

        Assert.Equal("*.png;*.jpg;*.svg", filter.Pattern);
    }

    [Fact]
    public void DefaultExtensionIsTheFirstExtensionWithoutItsDot()
    {
        var filter = new ShellFileDialogFilter("PDF document", ".pdf", ".PDF");

        Assert.Equal("pdf", filter.DefaultExtension);
    }

    [Fact]
    public void ExtensionsKeepTheirOrder()
    {
        string[] extensions = [".svg", ".png"];

        var filter = new ShellFileDialogFilter("Vector or raster", extensions);
        extensions[0] = ".bmp";

        Assert.Equal([".svg", ".png"], filter.Extensions);
    }

    [Theory]
    [InlineData("png")]
    [InlineData(".")]
    [InlineData(".p*g")]
    [InlineData(".png;.jpg")]
    [InlineData("")]
    public void ConstructorRejectsMalformedExtensions(string extension)
    {
        Assert.Throws<ArgumentException>(() => new ShellFileDialogFilter("Images", extension));
    }

    [Fact]
    public void ConstructorRejectsAMissingNameOrNoExtensions()
    {
        Assert.Throws<ArgumentException>(() => new ShellFileDialogFilter(" ", ".png"));
        Assert.Throws<ArgumentException>(() => new ShellFileDialogFilter("Images"));
    }
}
