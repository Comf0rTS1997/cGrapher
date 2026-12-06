using System.Buffers.Binary;
using System.Text;

namespace CGrapher.Pdf;

/// <summary>Reads strings from a font's 'name' table and writes the trimmed copy a subset carries.</summary>
internal static class PdfTrueTypeNames
{
    public const int FamilyId = 1;
    public const int PostScriptId = 6;

    private const string Tag = "name";
    private const int HeaderLength = 6;
    private const int RecordLength = 12;
    private const int MacintoshPlatform = 1;
    private const int WindowsPlatform = 3;
    private const int RomanEncoding = 0;
    private const int EnglishUnitedStates = 0x0409;

    // Copyright, family, subfamily, unique id, full name, version, PostScript name and trademark: enough to identify the font and keep its notices.
    private const int LastKeptId = 7;

    /// <summary>The name with the id, preferring US English Windows names, then any Windows name, then a Macintosh Roman one; null when absent.</summary>
    public static string? Find(ReadOnlySpan<byte> table, int nameId)
    {
        var data = new PdfTrueTypeData(table, Tag);
        string? anyWindows = null;
        string? macintosh = null;
        foreach (var record in Records(data))
        {
            if (record.NameId != nameId)
            {
                continue;
            }

            if (record.Platform == WindowsPlatform)
            {
                var text = Encoding.BigEndianUnicode.GetString(String(data, record));
                if (record.Language == EnglishUnitedStates)
                {
                    return text;
                }

                anyWindows ??= text;
            }
            else if (record.Platform == MacintoshPlatform && record.Encoding == RomanEncoding)
            {
                macintosh ??= Encoding.Latin1.GetString(String(data, record));
            }
        }

        return anyWindows ?? macintosh;
    }

    /// <summary>A format 0 table with only the Windows names that identify the font and carry its notices.</summary>
    public static byte[] Trim(ReadOnlySpan<byte> table)
    {
        var data = new PdfTrueTypeData(table, Tag);
        var kept = Records(data).Where(record => record.Platform == WindowsPlatform && record.NameId <= LastKeptId).ToList();
        var stringsStart = HeaderLength + (kept.Count * RecordLength);
        using var output = new MemoryStream();
        Span<byte> header = stackalloc byte[HeaderLength];
        BinaryPrimitives.WriteUInt16BigEndian(header[2..], (ushort)kept.Count);
        BinaryPrimitives.WriteUInt16BigEndian(header[4..], (ushort)stringsStart);
        output.Write(header);
        using var strings = new MemoryStream();
        Span<byte> entry = stackalloc byte[RecordLength];
        foreach (var record in kept)
        {
            var text = String(data, record);
            BinaryPrimitives.WriteUInt16BigEndian(entry, (ushort)record.Platform);
            BinaryPrimitives.WriteUInt16BigEndian(entry[2..], (ushort)record.Encoding);
            BinaryPrimitives.WriteUInt16BigEndian(entry[4..], (ushort)record.Language);
            BinaryPrimitives.WriteUInt16BigEndian(entry[6..], (ushort)record.NameId);
            BinaryPrimitives.WriteUInt16BigEndian(entry[8..], (ushort)text.Length);
            BinaryPrimitives.WriteUInt16BigEndian(entry[10..], (ushort)strings.Length);
            output.Write(entry);
            strings.Write(text);
        }

        strings.WriteTo(output);
        return output.ToArray();
    }

    private static List<Record> Records(PdfTrueTypeData data)
    {
        var count = data.UInt16(2);
        var stringsAt = data.UInt16(4);
        var records = new List<Record>(count);
        for (var i = 0; i < count; i++)
        {
            var at = HeaderLength + (i * RecordLength);
            records.Add(new Record(data.UInt16(at), data.UInt16(at + 2), data.UInt16(at + 4), data.UInt16(at + 6), data.UInt16(at + 8), stringsAt + data.UInt16(at + 10)));
        }

        return records;
    }

    private static ReadOnlySpan<byte> String(PdfTrueTypeData data, Record record) => data.Slice(record.Offset, record.Length);

    private readonly record struct Record(int Platform, int Encoding, int Language, int NameId, int Length, int Offset);
}
