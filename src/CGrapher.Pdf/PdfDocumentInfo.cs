using System.Globalization;
using System.Text;

namespace CGrapher.Pdf;

/// <summary>Document information dictionary entries; the creation date is given so identical input always gives identical files.</summary>
public sealed record PdfDocumentInfo
{
    private const string DateFormat = "yyyyMMddHHmmss";
    private const string DatePrefix = "D:";
    private const string UtcSuffix = "Z";
    private const char OffsetSeparator = '\'';
    private const char WestOfUtc = '-';
    private const char EastOfUtc = '+';
    private const string TwoDigits = "D2";
    private const char FirstPrintable = ' ';
    private const char LastPrintable = '~';

    // UTF-16BE with a byte order mark marks a PDF text string that is not PDFDocEncoding.
    private static readonly byte[] unicodeMarker = [0xFE, 0xFF];

    public PdfDocumentInfo(string title, string creator, string producer, DateTimeOffset creationDate)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(creator);
        ArgumentNullException.ThrowIfNull(producer);
        Title = title;
        Creator = creator;
        Producer = producer;
        CreationDate = creationDate;
    }

    public string Title { get; }

    /// <summary>Gets the application that created the content.</summary>
    public string Creator { get; }

    /// <summary>Gets the application that wrote the PDF.</summary>
    public string Producer { get; }

    public DateTimeOffset CreationDate { get; }

    internal PdfDictionary ToDictionary() => new PdfDictionary()
        .Add(PdfNames.Title, TextString(Title))
        .Add(PdfNames.Creator, TextString(Creator))
        .Add(PdfNames.Producer, TextString(Producer))
        .Add(PdfNames.CreationDate, new PdfString(Encoding.ASCII.GetBytes(FormatDate(CreationDate)), false));

    /// <summary>A text string: printable ASCII as a literal, anything else as UTF-16BE hex.</summary>
    internal static PdfString TextString(string text)
    {
        if (text.All(character => character is >= FirstPrintable and <= LastPrintable))
        {
            return new PdfString(Encoding.ASCII.GetBytes(text), false);
        }

        return new PdfString([.. unicodeMarker, .. Encoding.BigEndianUnicode.GetBytes(text)], true);
    }

    /// <summary>PDF date such as D:20261204153000+01'00'.</summary>
    internal static string FormatDate(DateTimeOffset date)
    {
        var text = new StringBuilder(DatePrefix).Append(date.ToString(DateFormat, CultureInfo.InvariantCulture));
        if (date.Offset == TimeSpan.Zero)
        {
            return text.Append(UtcSuffix).ToString();
        }

        var offset = date.Offset.Duration();
        return text.Append(date.Offset < TimeSpan.Zero ? WestOfUtc : EastOfUtc)
            .Append(offset.Hours.ToString(TwoDigits, CultureInfo.InvariantCulture))
            .Append(OffsetSeparator)
            .Append(offset.Minutes.ToString(TwoDigits, CultureInfo.InvariantCulture))
            .Append(OffsetSeparator)
            .ToString();
    }
}
