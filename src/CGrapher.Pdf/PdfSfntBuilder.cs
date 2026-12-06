using System.Buffers.Binary;
using System.Text;

namespace CGrapher.Pdf;

/// <summary>Assembles font tables into a TrueType file: sorted table directory, word-aligned tables, table checksums and the head checksum adjustment.</summary>
internal sealed class PdfSfntBuilder
{
    /// <summary>Whole-font checksum target: the head table's adjustment makes the file sum to this.</summary>
    public const uint ChecksumMagic = 0xB1B0AFBA;

    /// <summary>Byte offset of checkSumAdjustment in the head table.</summary>
    public const int AdjustmentOffset = 8;

    private const uint TrueTypeVersion = 0x00010000;
    private const int HeaderLength = 12;
    private const int RecordLength = 16;
    private const int WordLength = 4;

    private readonly SortedDictionary<string, byte[]> tables = new(StringComparer.Ordinal);

    public void Add(string tag, byte[] table)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (!tables.TryAdd(tag, table))
        {
            throw new InvalidOperationException($"The '{tag}' table was added twice.");
        }
    }

    /// <summary>Sum of the data as big-endian 32-bit words, the last one padded with zeros.</summary>
    public static uint Checksum(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        var whole = data.Length / WordLength * WordLength;
        for (var i = 0; i < whole; i += WordLength)
        {
            sum += BinaryPrimitives.ReadUInt32BigEndian(data[i..]);
        }

        if (whole < data.Length)
        {
            Span<byte> last = stackalloc byte[WordLength];
            data[whole..].CopyTo(last);
            sum += BinaryPrimitives.ReadUInt32BigEndian(last);
        }

        return sum;
    }

    public byte[] Build()
    {
        var count = tables.Count;
        var entrySelector = (int)Math.Log2(count);
        var searchRange = (1 << entrySelector) * RecordLength;
        var directory = new PdfBigEndianBuffer()
            .UInt32(TrueTypeVersion)
            .UInt16(count)
            .UInt16(searchRange)
            .UInt16(entrySelector)
            .UInt16((count * RecordLength) - searchRange);
        var body = new PdfBigEndianBuffer();
        var offset = HeaderLength + (count * RecordLength);
        foreach (var (tag, table) in tables)
        {
            // The head table's checksum is taken with its adjustment at zero, which the whole-file sum then sets.
            if (tag == PdfTrueTypeFont.Head)
            {
                BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(AdjustmentOffset), 0);
            }

            directory.Bytes(Encoding.ASCII.GetBytes(tag)).UInt32(Checksum(table)).UInt32((uint)(offset + body.Length)).UInt32((uint)table.Length);
            body.Bytes(table).PadToWord();
        }

        var font = directory.Bytes(body.ToArray()).ToArray();
        if (tables.ContainsKey(PdfTrueTypeFont.Head))
        {
            var headOffset = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(HeaderLength + (HeadIndex() * RecordLength) + 8));
            BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(headOffset + AdjustmentOffset), unchecked(ChecksumMagic - Checksum(font)));
        }

        return font;
    }

    private int HeadIndex() => tables.Keys.ToList().IndexOf(PdfTrueTypeFont.Head);
}
