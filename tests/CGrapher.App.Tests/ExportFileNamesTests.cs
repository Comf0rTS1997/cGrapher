using CGrapher.App.Export;
using CGrapher.Core.Export;

namespace CGrapher.App.Tests;

public sealed class ExportFileNamesTests
{
    [Theory]
    [InlineData("order-pipeline.cgraph", "order-pipeline")]
    [InlineData("Order Pipeline.CGRAPH", "Order Pipeline")]
    [InlineData("Untitled diagram", "Untitled diagram")]
    [InlineData("notes.v2.cgraph", "notes.v2")]
    [InlineData(".cgraph", ".cgraph")]
    public void DocumentNameDropsOnlyTheDiagramExtension(string displayName, string expected)
    {
        Assert.Equal(expected, ExportFileNames.DocumentName(displayName));
    }

    [Theory]
    [InlineData(ExportFormat.Png, "diagram.png")]
    [InlineData(ExportFormat.Jpeg, "diagram.jpg")]
    [InlineData(ExportFormat.Tiff, "diagram.tiff")]
    [InlineData(ExportFormat.Pdf, "diagram.pdf")]
    public void SuggestedAddsTheFormatExtension(ExportFormat format, string expected)
    {
        Assert.Equal(expected, ExportFileNames.Suggested("diagram.cgraph", ExportFormats.Get(format)));
    }
}
