using System.Buffers.Binary;

namespace CGrapher.Pdf;

/// <summary>Growable buffer of big-endian integers and raw bytes, for building font tables.</summary>
internal sealed class PdfBigEndianBuffer
{
    private const int WordLength = 4;

    private readonly MemoryStream stream = new();

    public int Length => (int)stream.Length;

    public PdfBigEndianBuffer UInt16(int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, checked((ushort)value));
        stream.Write(bytes);
        return this;
    }

    public PdfBigEndianBuffer Int16(int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(short)];
        BinaryPrimitives.WriteInt16BigEndian(bytes, checked((short)value));
        stream.Write(bytes);
        return this;
    }

    public PdfBigEndianBuffer UInt32(uint value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        stream.Write(bytes);
        return this;
    }

    public PdfBigEndianBuffer Bytes(ReadOnlySpan<byte> bytes)
    {
        stream.Write(bytes);
        return this;
    }

    /// <summary>Appends zeros up to the next multiple of four bytes, the alignment font tables and glyphs use.</summary>
    public PdfBigEndianBuffer PadToWord()
    {
        while (stream.Length % WordLength != 0)
        {
            stream.WriteByte(0);
        }

        return this;
    }

    public byte[] ToArray() => stream.ToArray();
}
