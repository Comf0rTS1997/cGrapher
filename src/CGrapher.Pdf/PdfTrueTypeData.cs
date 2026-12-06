using System.Buffers.Binary;

namespace CGrapher.Pdf;

/// <summary>Bounds-checked big-endian reads from one font table; reads past its end throw <see cref="PdfFontFormatException"/> naming the table.</summary>
internal readonly ref struct PdfTrueTypeData
{
    private const int UInt16Bytes = 2;
    private const int UInt32Bytes = 4;

    private readonly ReadOnlySpan<byte> data;
    private readonly string tag;

    public PdfTrueTypeData(ReadOnlySpan<byte> data, string tag)
    {
        this.data = data;
        this.tag = tag;
    }

    public int Length => data.Length;

    public ushort UInt16(int offset)
    {
        Require(offset, UInt16Bytes);
        return BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
    }

    public short Int16(int offset)
    {
        Require(offset, UInt16Bytes);
        return BinaryPrimitives.ReadInt16BigEndian(data[offset..]);
    }

    public uint UInt32(int offset)
    {
        Require(offset, UInt32Bytes);
        return BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);
    }

    public int Int32(int offset)
    {
        Require(offset, UInt32Bytes);
        return BinaryPrimitives.ReadInt32BigEndian(data[offset..]);
    }

    public ReadOnlySpan<byte> Slice(int offset, int length)
    {
        Require(offset, length);
        return data.Slice(offset, length);
    }

    /// <summary>Throws unless the bytes from the offset are inside the table.</summary>
    public void Require(int offset, int length)
    {
        if (offset < 0 || length < 0 || (long)offset + length > data.Length)
        {
            throw new PdfFontFormatException($"The font's '{tag}' table is truncated or points outside itself (byte {offset}, length {length}).");
        }
    }
}
