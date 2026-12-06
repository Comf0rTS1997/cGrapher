using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace CGrapher.Bench;

/// <summary>Minimal RGBA PNG encoder for the generated diagram images.</summary>
internal static class BenchPng
{
    private const int BytesPerPixel = 4;
    private const byte BitDepth = 8;
    private const byte ColorTypeRgba = 6;
    private const byte NoFilter = 0;
    private const uint CrcPolynomial = 0xEDB88320;
    private const int CrcTableSize = 256;
    private const int BitsPerByte = 8;
    private const int HeaderLength = 13;
    private const int BitDepthOffset = 8;
    private const int ColorTypeOffset = 9;
    private const int MinStripeWidth = 2;
    private const byte Opaque = 255;

    private static readonly byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly uint[] crcTable = BuildCrcTable();

    /// <summary>Square image of two-colour stripes whose width depends on the variant, so every variant decodes to different pixels.</summary>
    public static byte[] Stripes(int size, int variant, (byte R, byte G, byte B) first, (byte R, byte G, byte B) second)
    {
        var stripe = variant + MinStripeWidth;
        var raw = new byte[size * ((size * BytesPerPixel) + 1)];
        var index = 0;
        for (var y = 0; y < size; y++)
        {
            raw[index++] = NoFilter;
            for (var x = 0; x < size; x++)
            {
                var color = ((x + y) / stripe) % 2 == 0 ? first : second;
                raw[index++] = color.R;
                raw[index++] = color.G;
                raw[index++] = color.B;
                raw[index++] = Opaque;
            }
        }

        return Encode(size, size, raw);
    }

    private static byte[] Encode(int width, int height, byte[] raw)
    {
        using var output = new MemoryStream();
        output.Write(signature);
        var header = new byte[HeaderLength];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(sizeof(int)), height);
        header[BitDepthOffset] = BitDepth;
        header[ColorTypeOffset] = ColorTypeRgba;
        WriteChunk(output, "IHDR", header);
        WriteChunk(output, "IDAT", Deflate(raw));
        WriteChunk(output, "IEND", []);
        return output.ToArray();
    }

    private static byte[] Deflate(byte[] raw)
    {
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, true))
        {
            zlib.Write(raw);
        }

        return compressed.ToArray();
    }

    private static void WriteChunk(Stream output, string type, byte[] data)
    {
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        output.Write(length);
        var typeBytes = Encoding.ASCII.GetBytes(type);
        output.Write(typeBytes);
        output.Write(data);
        var crc = Crc(Crc(uint.MaxValue, typeBytes), data) ^ uint.MaxValue;
        Span<byte> crcBytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        output.Write(crcBytes);
    }

    private static uint Crc(uint crc, byte[] data)
    {
        foreach (var value in data)
        {
            crc = crcTable[(crc ^ value) & byte.MaxValue] ^ (crc >> BitsPerByte);
        }

        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[CrcTableSize];
        for (uint n = 0; n < CrcTableSize; n++)
        {
            var c = n;
            for (var k = 0; k < BitsPerByte; k++)
            {
                c = (c & 1) != 0 ? CrcPolynomial ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
