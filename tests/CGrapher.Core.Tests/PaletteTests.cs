using CGrapher.Core.Model;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Tests;

public sealed class PaletteTests
{
    [Theory]
    [InlineData(PaletteKey.Blue, "#e3eefa", "#0f6cbd", "#13304b", "#4aa0f0")]
    [InlineData(PaletteKey.Teal, "#ddf3f1", "#03787c", "#0f3533", "#45bcbf")]
    [InlineData(PaletteKey.Green, "#e3f3df", "#107c10", "#18361a", "#5cb85c")]
    [InlineData(PaletteKey.Yellow, "#fdf5d3", "#a37c00", "#3a3212", "#e0bd3e")]
    [InlineData(PaletteKey.Orange, "#fde8dc", "#c4500f", "#40240f", "#f08b54")]
    [InlineData(PaletteKey.Red, "#fce3e5", "#c42b1c", "#3f1b1d", "#f0787b")]
    [InlineData(PaletteKey.Purple, "#efe7f8", "#7e5bb5", "#2d2340", "#b597e3")]
    [InlineData(PaletteKey.Gray, "#f0f0f0", "#6b6b6b", "#323232", "#a3a3a3")]
    public void PaletteMatchesTheDesign(PaletteKey key, string lightFill, string lightStroke, string darkFill, string darkStroke)
    {
        var light = PaletteResolver.Swatch(key, PaletteTheme.Light);
        var dark = PaletteResolver.Swatch(DiagramColor.FromKey(key), PaletteTheme.Dark);

        Assert.Equal((lightFill, lightStroke), (light.Fill.ToHex(), light.Stroke.ToHex()));
        Assert.Equal((darkFill, darkStroke), (dark.Fill.ToHex(), dark.Stroke.ToHex()));
    }

    [Fact]
    public void CustomColourFillIsMixedTowardTheThemeBackground()
    {
        var color = DiagramColor.FromRgb(PaletteRgb.Parse("#0f6cbd"));

        var light = PaletteResolver.Swatch(color, PaletteTheme.Light);
        var dark = PaletteResolver.Swatch(color, PaletteTheme.Dark);

        Assert.Equal("#d9e7f4", light.Fill.ToHex());
        Assert.Equal("#0f6cbd", light.Stroke.ToHex());
        Assert.Equal("#183249", dark.Fill.ToHex());
        Assert.Equal("#0f6cbd", dark.Stroke.ToHex());
    }

    [Fact]
    public void TextColourResolvesKeysToTheirStrokeAndKeepsCustomValues()
    {
        Assert.Null(PaletteResolver.TextColor(null, PaletteTheme.Light));
        Assert.Equal("#c42b1c", PaletteResolver.TextColor(DiagramColor.FromKey(PaletteKey.Red), PaletteTheme.Light)!.Value.ToHex());
        Assert.Equal("#f0787b", PaletteResolver.TextColor(DiagramColor.FromKey(PaletteKey.Red), PaletteTheme.Dark)!.Value.ToHex());
        Assert.Equal("#123456", PaletteResolver.TextColor(DiagramColor.Parse("#123456"), PaletteTheme.Dark)!.Value.ToHex());
        Assert.Equal("#1b1b1b", PaletteResolver.DefaultTextColor(PaletteTheme.Light).ToHex());
    }

    [Fact]
    public void ColoursRoundTripThroughText()
    {
        Assert.Equal("blue", DiagramColor.Blue.ToString());
        Assert.Equal(DiagramColor.Gray, DiagramColor.Parse("gray"));
        Assert.Equal("#abcdef", DiagramColor.Parse("#ABCDEF").ToString());
        Assert.Equal("#ABCDEF", PaletteResolver.DisplayName(DiagramColor.Parse("#abcdef")));
        Assert.Equal("Purple", PaletteResolver.DisplayName(DiagramColor.FromKey(PaletteKey.Purple)));
        Assert.Equal(default, DiagramColor.Blue);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Blue")]
    [InlineData("3")]
    [InlineData("#12345")]
    [InlineData("#12345g")]
    [InlineData("123456")]
    public void InvalidColourTextIsRejected(string text)
    {
        Assert.False(DiagramColor.TryParse(text, out _));
        Assert.Throws<FormatException>(() => DiagramColor.Parse(text));
    }
}
