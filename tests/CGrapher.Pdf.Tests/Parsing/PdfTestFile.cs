using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace CGrapher.Pdf.Tests.Parsing;

/// <summary>A parsed and validated PDF file: every xref offset points at its "n 0 obj", every reference resolves, stream lengths match and Flate streams inflate.</summary>
internal sealed partial class PdfTestFile
{
    private const string HeaderText = "%PDF-1.7";
    private const string StartXref = "startxref";
    private const string EndOfFile = "%%EOF";
    private const int XrefEntryLength = 20;
    private const string FlateDecode = "FlateDecode";

    private readonly byte[] data;
    private readonly Dictionary<int, object?> objects = [];

    private PdfTestFile(byte[] data)
    {
        this.data = data;
    }

    public PdfTestDictionary Trailer { get; private set; } = new();

    public IReadOnlyDictionary<int, object?> Objects => objects;

    public PdfTestDictionary Catalog => Dictionary(Trailer["Root"]);

    public PdfTestDictionary Info => Dictionary(Trailer["Info"]);

    public IReadOnlyList<PdfTestDictionary> Pages =>
        ((List<object?>)Dictionary(Catalog["Pages"])["Kids"]!).Select(Dictionary).ToList();

    /// <summary>Parses and validates the bytes; any violation throws <see cref="PdfTestValidationException"/>.</summary>
    public static PdfTestFile Parse(byte[] bytes)
    {
        var file = new PdfTestFile(bytes);
        file.ReadStructure();
        file.CheckReferences();
        return file;
    }

    public object? Resolve(object? value)
    {
        while (value is PdfTestReference reference)
        {
            value = objects[reference.Number];
        }

        return value;
    }

    /// <summary>The value as a dictionary; a stream gives its dictionary.</summary>
    public PdfTestDictionary Dictionary(object? value) => Resolve(value) switch
    {
        PdfTestDictionary dictionary => dictionary,
        PdfTestStream stream => stream.Dictionary,
        var other => throw new PdfTestValidationException($"Expected a dictionary, found {other}."),
    };

    public PdfTestStream Stream(object? value) =>
        Resolve(value) as PdfTestStream ?? throw new PdfTestValidationException($"Expected a stream, found {value}.");

    public byte[] PageContent(int index) => Stream(Pages[index]["Contents"]).Decoded;

    public IReadOnlyList<PdfTestOperation> PageOperations(int index) => PdfTestContent.Parse(PageContent(index));

    /// <summary>The resource dictionary entry of a page, such as its /Font or /ExtGState dictionary.</summary>
    public PdfTestDictionary PageResources(int index, string category) => Dictionary(Dictionary(Pages[index]["Resources"])[category]);

    [GeneratedRegex(@"^(\d{10}) (\d{5}) ([nf])(\r\n| \n| \r)$")]
    private static partial Regex XrefEntry();

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new PdfTestValidationException(message);
        }
    }

    private void ReadStructure()
    {
        Require(Encoding.ASCII.GetString(data, 0, HeaderText.Length) == HeaderText, "The file does not start with %PDF-1.7.");
        var text = Encoding.Latin1.GetString(data);
        Require(text.TrimEnd().EndsWith(EndOfFile, StringComparison.Ordinal), "The file does not end with %%EOF.");
        var startXref = text.LastIndexOf(StartXref, StringComparison.Ordinal);
        Require(startXref > 0, "The file has no startxref.");
        var lexer = new PdfTestLexer(data, startXref + StartXref.Length);
        var xrefOffset = Convert.ToInt32(lexer.ReadValue(), CultureInfo.InvariantCulture);
        var entries = ReadXref(xrefOffset, out var trailerStart);
        var trailerLexer = new PdfTestLexer(data, trailerStart);
        Trailer = (PdfTestDictionary)trailerLexer.ReadValue()!;
        Require(Convert.ToInt32(Trailer["Size"], CultureInfo.InvariantCulture) == entries.Count, "The trailer /Size does not match the xref table.");
        for (var number = 1; number < entries.Count; number++)
        {
            objects[number] = ReadObject(number, entries[number]);
        }
    }

    private List<long> ReadXref(int offset, out int trailerStart)
    {
        var lexer = new PdfTestLexer(data, offset);
        lexer.ExpectKeyword("xref");
        Require(Convert.ToInt64(lexer.ReadValue(), CultureInfo.InvariantCulture) == 0, "The xref table does not start at object 0.");
        var count = Convert.ToInt32(lexer.ReadValue(), CultureInfo.InvariantCulture);
        var position = lexer.Position;
        while (PdfTestLexer.IsWhitespace(data[position]))
        {
            position++;
        }

        var entries = new List<long>();
        for (var i = 0; i < count; i++)
        {
            var match = XrefEntry().Match(Encoding.ASCII.GetString(data, position + (i * XrefEntryLength), XrefEntryLength));
            Require(match.Success, $"Xref entry {i} is not 20 bytes in the standard layout.");
            var free = match.Groups[3].Value == "f";
            Require(free == (i == 0), $"Xref entry {i} is {(free ? "free" : "in use")}.");
            entries.Add(long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
        }

        var trailer = new PdfTestLexer(data, position + (count * XrefEntryLength));
        trailer.ExpectKeyword("trailer");
        trailerStart = trailer.Position;
        return entries;
    }

    private object? ReadObject(int number, long offset)
    {
        var lexer = new PdfTestLexer(data, (int)offset);
        Require(Convert.ToInt32(lexer.ReadValue(), CultureInfo.InvariantCulture) == number, $"The xref offset of object {number} does not point at '{number} 0 obj'.");
        Require(Convert.ToInt32(lexer.ReadValue(), CultureInfo.InvariantCulture) == 0, $"Object {number} does not have generation 0.");
        lexer.ExpectKeyword("obj");
        var value = lexer.ReadValue();
        var next = lexer.ReadValue();
        if (next is PdfTestKeyword { Value: "stream" })
        {
            value = ReadStream(number, (PdfTestDictionary)value!, lexer);
            next = lexer.ReadValue();
        }

        Require(next is PdfTestKeyword { Value: "endobj" }, $"Object {number} does not end with endobj.");
        return value;
    }

    private PdfTestStream ReadStream(int number, PdfTestDictionary dictionary, PdfTestLexer lexer)
    {
        var start = lexer.Position;
        start += data[start] == '\r' ? 2 : 1;
        var length = Convert.ToInt32(dictionary["Length"], CultureInfo.InvariantCulture);
        Require(start + length <= data.Length, $"The /Length of stream {number} runs past the end of the file.");
        var raw = data.AsSpan(start, length).ToArray();
        lexer.Position = start + length;
        lexer.ExpectKeyword("endstream");
        var decoded = dictionary.NameOf("Filter") == FlateDecode ? Inflate(number, raw) : raw;
        return new PdfTestStream(dictionary, raw, decoded);
    }

    private static byte[] Inflate(int number, byte[] raw)
    {
        try
        {
            using var input = new ZLibStream(new MemoryStream(raw), CompressionMode.Decompress);
            using var output = new MemoryStream();
            input.CopyTo(output);
            return output.ToArray();
        }
        catch (InvalidDataException exception)
        {
            throw new PdfTestValidationException($"Stream {number} does not inflate: {exception.Message}");
        }
    }

    private void CheckReferences()
    {
        var pending = new Stack<object?>(objects.Values.Append(Trailer));
        while (pending.Count > 0)
        {
            switch (pending.Pop())
            {
                case PdfTestReference reference:
                    Require(objects.ContainsKey(reference.Number) && reference.Generation == 0, $"Reference {reference.Number} {reference.Generation} R does not resolve.");
                    break;
                case PdfTestDictionary dictionary:
                    dictionary.Values.ToList().ForEach(pending.Push);
                    break;
                case PdfTestStream stream:
                    pending.Push(stream.Dictionary);
                    break;
                case List<object?> array:
                    array.ForEach(pending.Push);
                    break;
            }
        }
    }
}
