namespace CGrapher.Pdf.Tests.Support;

/// <summary>Minimal JPEG byte streams: markers and a frame header, enough for the writer's pass-through checks.</summary>
internal static class PdfTestJpegs
{
    public const byte Baseline = 0xC0;
    public const byte Progressive = 0xC2;
    public const byte Lossless = 0xC3;

    public static byte[] Create(byte frameMarker, int width, int height, int components, int precision, bool adobe)
    {
        var jpeg = new PdfBigEndianBuffer().UInt16(0xFFD8);
        if (adobe)
        {
            jpeg.UInt16(0xFFEE).UInt16(14).Bytes("Adobe"u8).UInt16(100).UInt16(0).UInt16(0).Bytes([2]);
        }

        jpeg.UInt16(0xFF00 | frameMarker).UInt16(8 + (3 * components)).Bytes([(byte)precision]).UInt16(height).UInt16(width).Bytes([(byte)components]);
        for (var i = 1; i <= components; i++)
        {
            jpeg.Bytes([(byte)i, 0x11, 0]);
        }

        // A scan header with fake entropy-coded data; nothing after the scan marker is read.
        return jpeg.UInt16(0xFFDA).UInt16(8).Bytes([1, 1, 0, 0, 63, 0]).Bytes([0x12, 0x34, 0x56]).UInt16(0xFFD9).ToArray();
    }

    public static byte[] Rgb(int width, int height) => Create(Baseline, width, height, 3, 8, false);
}
