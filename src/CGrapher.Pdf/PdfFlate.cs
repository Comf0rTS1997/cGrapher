using System.IO.Compression;

namespace CGrapher.Pdf;

/// <summary>Flate (zlib) compression for stream data; the same input always gives the same bytes.</summary>
internal static class PdfFlate
{
    public static byte[] Compress(ReadOnlySpan<byte> data)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, true))
        {
            zlib.Write(data);
        }

        return output.ToArray();
    }
}
