using CGrapher.Pdf.Tests.Parsing;

namespace CGrapher.Pdf.Tests.Support;

/// <summary>Documents with a fixed creation date, saved to bytes and parsed back.</summary>
internal static class PdfTestDocuments
{
    public const string Title = "Test diagram";
    public const string Application = "cGrapher";

    public static DateTimeOffset FixedDate { get; } = new(2026, 12, 4, 15, 30, 0, TimeSpan.FromHours(1));

    public static PdfDocument Create() => Create(FixedDate);

    public static PdfDocument Create(DateTimeOffset date) => new(new PdfDocumentInfo(Title, Application, Application, date));

    /// <summary>A document with one A4 portrait page.</summary>
    public static (PdfDocument Document, PdfCanvas Canvas) WithPage()
    {
        var document = Create();
        return (document, document.AddPage(595.276, 841.89).Canvas);
    }

    public static byte[] Save(PdfDocument document)
    {
        using var stream = new MemoryStream();
        document.Save(stream);
        return stream.ToArray();
    }

    public static PdfTestFile SaveAndParse(PdfDocument document) => PdfTestFile.Parse(Save(document));
}
