using System.Globalization;
using System.Security.Cryptography;

namespace CGrapher.Pdf;

/// <summary>Serialises the object table as a PDF file: header, objects, cross-reference table and trailer.</summary>
internal static class PdfFileWriter
{
    private const string Header = "%PDF-1.7\n";
    private const string ObjectStart = " 0 obj\n";
    private const string ObjectEnd = "\nendobj\n";
    private const string XrefStart = "xref\n0 ";
    private const string FreeEntry = "0000000000 65535 f\r\n";
    private const string UsedEntrySuffix = " 00000 n\r\n";
    private const string OffsetFormat = "D10";
    private const string Trailer = "trailer\n";
    private const string StartXref = "\nstartxref\n";
    private const string EndOfFile = "\n%%EOF\n";

    /// <summary>Bytes of each half of the file identifier, taken from a hash of everything before the trailer.</summary>
    private const int IdLength = 16;

    // A comment with bytes above 127 tells transfer tools the file is binary.
    private static readonly byte[] binaryMarker = [(byte)'%', 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n'];

    public static void Write(Stream output, PdfObjectTable table, PdfReference root, PdfReference info)
    {
        ArgumentNullException.ThrowIfNull(output);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var sink = new Sink(output, hash);
        var buffer = new PdfByteWriter();
        sink.Write(buffer.Ascii(Header).Bytes(binaryMarker));
        var offsets = new long[table.Count];
        for (var number = 1; number <= table.Count; number++)
        {
            offsets[number - 1] = sink.Position;
            WriteObject(sink, buffer, number, table.Get(number));
        }

        var xrefOffset = sink.Position;
        WriteXref(sink, buffer, offsets);
        var id = hash.GetHashAndReset().AsSpan(0, IdLength).ToArray();
        WriteTrailer(sink, buffer, table.Count, root, info, id, xrefOffset);
    }

    private static void WriteObject(Sink sink, PdfByteWriter buffer, int number, PdfObject value)
    {
        buffer.Integer(number).Ascii(ObjectStart);
        if (value is PdfStream stream)
        {
            // Stream data goes straight to the output instead of through the buffer, so large images are not copied twice.
            stream.WriteStart(buffer);
            sink.Write(buffer);
            sink.Write(stream.Data);
            PdfStream.WriteEnd(buffer);
        }
        else
        {
            value.WriteTo(buffer);
        }

        sink.Write(buffer.Ascii(ObjectEnd));
    }

    private static void WriteXref(Sink sink, PdfByteWriter buffer, long[] offsets)
    {
        buffer.Ascii(XrefStart).Integer(offsets.Length + 1).NewLine().Ascii(FreeEntry);
        foreach (var offset in offsets)
        {
            buffer.Ascii(offset.ToString(OffsetFormat, CultureInfo.InvariantCulture)).Ascii(UsedEntrySuffix);
        }

        sink.Write(buffer);
    }

    private static void WriteTrailer(Sink sink, PdfByteWriter buffer, int count, PdfReference root, PdfReference info, byte[] id, long xrefOffset)
    {
        var ids = new PdfArray().Add(new PdfString(id, true)).Add(new PdfString(id, true));
        var trailer = new PdfDictionary()
            .AddInteger(PdfNames.Size, count + 1)
            .Add(PdfNames.Root, root)
            .Add(PdfNames.Info, info)
            .Add(PdfNames.Id, ids);
        buffer.Ascii(Trailer);
        trailer.WriteTo(buffer);
        buffer.Ascii(StartXref).Integer(xrefOffset).Ascii(EndOfFile);
        sink.Write(buffer);
    }

    /// <summary>The output stream with a running byte count and hash.</summary>
    private sealed class Sink(Stream output, IncrementalHash hash)
    {
        public long Position { get; private set; }

        public void Write(PdfByteWriter buffer)
        {
            Write(buffer.WrittenSpan);
            buffer.Clear();
        }

        public void Write(ReadOnlySpan<byte> bytes)
        {
            output.Write(bytes);
            hash.AppendData(bytes);
            Position += bytes.Length;
        }
    }
}
