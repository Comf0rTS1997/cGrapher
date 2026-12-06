using System.Text;

namespace CGrapher.Pdf.Tests.Parsing;

/// <summary>A PDF name such as /Type, without the slash.</summary>
internal sealed record PdfTestName(string Value);

/// <summary>A string object's bytes.</summary>
internal sealed record PdfTestString(byte[] Bytes)
{
    private static readonly byte[] unicodeMarker = [0xFE, 0xFF];

    /// <summary>The bytes as a PDF text string: UTF-16BE after a byte order mark, else Latin-1.</summary>
    public string Text => Bytes.AsSpan().StartsWith(unicodeMarker)
        ? Encoding.BigEndianUnicode.GetString(Bytes, unicodeMarker.Length, Bytes.Length - unicodeMarker.Length)
        : Encoding.Latin1.GetString(Bytes);
}

/// <summary>An indirect reference "n g R".</summary>
internal sealed record PdfTestReference(int Number, int Generation);

/// <summary>A bare keyword, such as a content stream operator.</summary>
internal sealed record PdfTestKeyword(string Value);

/// <summary>A dictionary by key name.</summary>
internal sealed class PdfTestDictionary : Dictionary<string, object?>
{
    public PdfTestDictionary()
        : base(StringComparer.Ordinal)
    {
    }

    public string? NameOf(string key) => TryGetValue(key, out var value) && value is PdfTestName name ? name.Value : null;
}

/// <summary>A stream: its dictionary, the bytes between the keywords and the bytes after its filters.</summary>
internal sealed record PdfTestStream(PdfTestDictionary Dictionary, byte[] Raw, byte[] Decoded);

/// <summary>One content stream operation: operands then operator.</summary>
internal sealed record PdfTestOperation(string Operator, IReadOnlyList<object?> Operands)
{
    public double Number(int index) => Convert.ToDouble(Operands[index], System.Globalization.CultureInfo.InvariantCulture);

    public string Name(int index) => ((PdfTestName)Operands[index]!).Value;

    public override string ToString() => string.Join(' ', Operands.Select(Format).Append(Operator));

    private static string Format(object? operand) => operand switch
    {
        PdfTestName name => "/" + name.Value,
        PdfTestString text => "<" + Convert.ToHexString(text.Bytes) + ">",
        List<object?> array => "[" + string.Join(' ', array.Select(Format)) + "]",
        double real => real.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => Convert.ToString(operand, System.Globalization.CultureInfo.InvariantCulture) ?? "null",
    };
}

/// <summary>The file breaks a rule of PDF syntax or structure.</summary>
internal sealed class PdfTestValidationException(string message) : Exception(message);
