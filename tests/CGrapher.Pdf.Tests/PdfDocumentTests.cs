using CGrapher.Pdf.Tests.Parsing;
using CGrapher.Pdf.Tests.Support;

namespace CGrapher.Pdf.Tests;

public sealed class PdfDocumentTests
{
    [Fact]
    public void SavedFileHasValidStructure()
    {
        var (document, canvas) = PdfTestDocuments.WithPage();
        canvas.AppendRectangle(10, 10, 100, 50);
        canvas.Fill(PdfFillRule.NonZero);

        var bytes = PdfTestDocuments.Save(document);
        var file = PdfTestFile.Parse(bytes);

        Assert.StartsWith("%PDF-1.7\n%", System.Text.Encoding.Latin1.GetString(bytes, 0, 10), StringComparison.Ordinal);
        Assert.Equal("Catalog", file.Catalog.NameOf("Type"));
        Assert.Equal("Pages", file.Dictionary(file.Catalog["Pages"]).NameOf("Type"));
        Assert.Single(file.Pages);
        Assert.Equal(1L, file.Dictionary(file.Catalog["Pages"])["Count"]);
    }

    [Fact]
    public void PageHasItsMediaBoxAndATopLeftOriginTransform()
    {
        var document = PdfTestDocuments.Create();
        document.AddPage(300, 200);

        var file = PdfTestDocuments.SaveAndParse(document);
        var page = file.Pages[0];
        var mediaBox = ((List<object?>)page["MediaBox"]!).Select(value => Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture));
        var first = file.PageOperations(0)[0];

        Assert.Equal([0, 0, 300, 200], mediaBox);
        Assert.Equal("cm", first.Operator);
        Assert.Equal([1, 0, 0, -1, 0, 200], Enumerable.Range(0, 6).Select(first.Number));
    }

    [Fact]
    public void InfoHoldsTitleCreatorProducerAndDate()
    {
        var file = PdfTestDocuments.SaveAndParse(WithEmptyPage(PdfTestDocuments.Create()));

        Assert.Equal(PdfTestDocuments.Title, ((PdfTestString)file.Info["Title"]!).Text);
        Assert.Equal("cGrapher", ((PdfTestString)file.Info["Creator"]!).Text);
        Assert.Equal("cGrapher", ((PdfTestString)file.Info["Producer"]!).Text);
        Assert.Equal("D:20261204153000+01'00'", ((PdfTestString)file.Info["CreationDate"]!).Text);
    }

    [Fact]
    public void TitleOutsideAsciiIsWrittenAsUnicode()
    {
        var document = new PdfDocument(new PdfDocumentInfo("Größe (Plan) 計画 😀", "cGrapher", "cGrapher", PdfTestDocuments.FixedDate));

        var file = PdfTestDocuments.SaveAndParse(WithEmptyPage(document));

        Assert.Equal("Größe (Plan) 計画 😀", ((PdfTestString)file.Info["Title"]!).Text);
    }

    [Fact]
    public void TrailerHasADocumentIdOfTwoSixteenByteStrings()
    {
        var file = PdfTestDocuments.SaveAndParse(WithEmptyPage(PdfTestDocuments.Create()));
        var ids = (List<object?>)file.Trailer["ID"]!;

        Assert.Equal(2, ids.Count);
        Assert.All(ids, id => Assert.Equal(16, ((PdfTestString)id!).Bytes.Length));
    }

    [Fact]
    public void ViewersAreAskedToShowTheTitle()
    {
        var file = PdfTestDocuments.SaveAndParse(WithEmptyPage(PdfTestDocuments.Create()));

        Assert.Equal(true, file.Dictionary(file.Catalog["ViewerPreferences"])["DisplayDocTitle"]);
    }

    [Fact]
    public void UtcDatesEndWithZ()
    {
        Assert.Equal("D:20260102030405Z", PdfDocumentInfo.FormatDate(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)));
        Assert.Equal("D:20260102030405-05'30'", PdfDocumentInfo.FormatDate(new DateTimeOffset(2026, 1, 2, 3, 4, 5, new TimeSpan(-5, -30, 0))));
    }

    [Fact]
    public void SavingTwiceThrows()
    {
        var document = WithEmptyPage(PdfTestDocuments.Create());
        PdfTestDocuments.Save(document);

        Assert.Throws<InvalidOperationException>(() => PdfTestDocuments.Save(document));
    }

    [Fact]
    public void DocumentWithoutPagesCannotBeSaved()
    {
        Assert.Throws<InvalidOperationException>(() => PdfTestDocuments.Save(PdfTestDocuments.Create()));
    }

    [Fact]
    public void UnbalancedSaveStateFailsTheSave()
    {
        var (document, canvas) = PdfTestDocuments.WithPage();
        canvas.SaveState();

        var exception = Assert.Throws<InvalidOperationException>(() => PdfTestDocuments.Save(document));
        Assert.Contains("SaveState", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(14401)]
    [InlineData(double.NaN)]
    public void PageSidesOutsidePdfLimitsThrow(double side)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PdfTestDocuments.Create().AddPage(side, 100));
    }

    [Fact]
    public void IdenticalInputGivesIdenticalBytes()
    {
        var first = PdfTestDocuments.Save(PdfTestScenes.Rich(PdfTestDocuments.Create()));
        var second = PdfTestDocuments.Save(PdfTestScenes.Rich(PdfTestDocuments.Create()));

        Assert.Equal(first, second);
    }

    [Fact]
    public void AnotherCreationDateChangesTheDateAndId()
    {
        var first = PdfTestFile.Parse(PdfTestDocuments.Save(PdfTestScenes.Rich(PdfTestDocuments.Create())));
        var second = PdfTestFile.Parse(PdfTestDocuments.Save(PdfTestScenes.Rich(PdfTestDocuments.Create(PdfTestDocuments.FixedDate.AddSeconds(1)))));

        Assert.NotEqual(((PdfTestString)((List<object?>)first.Trailer["ID"]!)[0]!).Bytes, ((PdfTestString)((List<object?>)second.Trailer["ID"]!)[0]!).Bytes);
    }

    [Fact]
    public void RichDocumentIsValid()
    {
        var file = PdfTestDocuments.SaveAndParse(PdfTestScenes.Rich(PdfTestDocuments.Create()));

        Assert.NotEmpty(file.PageOperations(0));
        Assert.True(file.Objects.Count > 10);
    }

    private static PdfDocument WithEmptyPage(PdfDocument document)
    {
        document.AddPage(100, 100);
        return document;
    }
}
