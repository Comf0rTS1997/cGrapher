namespace CGrapher.Pdf;

/// <summary>An array of values.</summary>
internal sealed class PdfArray : PdfObject
{
    private const byte Open = (byte)'[';
    private const byte Close = (byte)']';

    private readonly List<PdfObject> items = [];

    public PdfArray Add(PdfObject item)
    {
        ArgumentNullException.ThrowIfNull(item);
        items.Add(item);
        return this;
    }

    public PdfArray AddReal(double value, int decimals) => Add(new PdfReal(value, decimals));

    public PdfArray AddInteger(long value) => Add(new PdfInteger(value));

    public override void WriteTo(PdfByteWriter writer)
    {
        writer.Byte(Open);
        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0)
            {
                writer.Space();
            }

            items[i].WriteTo(writer);
        }

        writer.Byte(Close);
    }
}

/// <summary>A dictionary whose entries are written in the order they were added, so output is deterministic.</summary>
internal sealed class PdfDictionary : PdfObject
{
    private const string Open = "<<";
    private const string Close = ">>";

    private readonly List<KeyValuePair<string, PdfObject>> entries = [];

    public PdfDictionary Add(string key, PdfObject value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(value);
        if (entries.Exists(entry => entry.Key == key))
        {
            throw new InvalidOperationException($"The dictionary already has a /{key} entry.");
        }

        entries.Add(new KeyValuePair<string, PdfObject>(key, value));
        return this;
    }

    public PdfDictionary AddName(string key, string name) => Add(key, new PdfName(name));

    public PdfDictionary AddInteger(string key, long value) => Add(key, new PdfInteger(value));

    public PdfDictionary AddReal(string key, double value, int decimals) => Add(key, new PdfReal(value, decimals));

    public override void WriteTo(PdfByteWriter writer)
    {
        writer.Ascii(Open);
        foreach (var (key, value) in entries)
        {
            writer.Name(key).Space();
            value.WriteTo(writer);
            writer.Space();
        }

        writer.Ascii(Close);
    }
}

/// <summary>A stream: a dictionary, to which /Length is added when written, and its encoded data.</summary>
internal sealed class PdfStream : PdfObject
{
    private const string StreamStart = "stream\n";
    private const string StreamEnd = "\nendstream";

    /// <summary>Wraps already encoded data; the dictionary gets its /Length entry here.</summary>
    public PdfStream(PdfDictionary dictionary, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(data);
        dictionary.AddInteger(PdfNames.Length, data.Length);
        Dictionary = dictionary;
        Data = data;
    }

    public PdfDictionary Dictionary { get; }

    public byte[] Data { get; }

    /// <summary>A stream whose data is Flate compressed, with any extra dictionary entries already set.</summary>
    public static PdfStream Compressed(PdfDictionary dictionary, ReadOnlySpan<byte> data)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        dictionary.AddName(PdfNames.Filter, PdfNames.FlateDecode);
        return new PdfStream(dictionary, PdfFlate.Compress(data));
    }

    /// <summary>Writes the dictionary and the "stream" keyword; the data and the end keyword follow through <see cref="WriteEnd"/>.</summary>
    public void WriteStart(PdfByteWriter writer)
    {
        Dictionary.WriteTo(writer);
        writer.NewLine().Ascii(StreamStart);
    }

    public static void WriteEnd(PdfByteWriter writer) => writer.Ascii(StreamEnd);

    public override void WriteTo(PdfByteWriter writer)
    {
        WriteStart(writer);
        writer.Bytes(Data);
        WriteEnd(writer);
    }
}
