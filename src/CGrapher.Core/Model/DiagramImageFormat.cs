using System.Buffers.Binary;
using System.Globalization;

namespace CGrapher.Core.Model;

/// <summary>Encoded image types the document stores, with size checks that read only the header and never decode pixels.</summary>
public static class DiagramImageFormat
{
    public const string PngMimeType = "image/png";

    public const string JpegMimeType = "image/jpeg";

    /// <summary>Largest encoded image accepted; editor imports stay far below it.</summary>
    public const int MaxEncodedBytes = 8 * 1024 * 1024;

    /// <summary>Longest side in pixels accepted; four times the editor's import size, leaving room for files made elsewhere.</summary>
    public const int MaxPixelSide = 2048;

    private const int PngIhdrTypeOffset = 12;
    private const int PngWidthOffset = 16;
    private const int PngHeightOffset = 20;
    private const int PngHeaderLength = 24;
    private const byte JpegMarkerPrefix = 0xFF;
    private const byte JpegEndOfImage = 0xD9;
    private const byte JpegStartOfScan = 0xDA;
    private const byte JpegTemporary = 0x01;
    private const byte JpegRestartFirst = 0xD0;
    private const byte JpegRestartLast = 0xD7;
    private const byte JpegFrameFirst = 0xC0;
    private const byte JpegFrameLast = 0xCF;
    private const byte JpegHuffmanTable = 0xC4;
    private const byte JpegExtension = 0xC8;
    private const byte JpegArithmeticCoding = 0xCC;
    private const int JpegLengthSize = 2;
    private const int JpegFrameHeightOffset = 3;
    private const int JpegFrameWidthOffset = 5;
    private const int JpegFrameMinLength = 8;

    private static readonly byte[] pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] pngIhdrType = "IHDR"u8.ToArray();
    private static readonly byte[] jpegStartOfImage = [0xFF, 0xD8];

    /// <summary>Why the bytes cannot be stored as an image of that type, or null when they can.</summary>
    public static string? FindProblem(ReadOnlySpan<byte> data, string mimeType)
    {
        ArgumentNullException.ThrowIfNull(mimeType);
        if (mimeType is not (PngMimeType or JpegMimeType))
        {
            return $"'{mimeType}' is not one of: {PngMimeType}, {JpegMimeType}";
        }

        if (data.Length > MaxEncodedBytes)
        {
            return string.Create(CultureInfo.InvariantCulture, $"the image has {data.Length} bytes, more than the {MaxEncodedBytes} allowed");
        }

        if (ReadPixelSize(data, mimeType) is not { } size)
        {
            return $"the data is not a valid {mimeType} image";
        }

        var (width, height) = size;
        return width > MaxPixelSide || height > MaxPixelSide
            ? string.Create(CultureInfo.InvariantCulture, $"the image is {width} x {height} pixels, more than {MaxPixelSide} on a side")
            : null;
    }

    /// <summary>Pixel size from the PNG IHDR or JPEG frame header, or null when the header is missing or damaged.</summary>
    public static (int Width, int Height)? ReadPixelSize(ReadOnlySpan<byte> data, string mimeType) => mimeType switch
    {
        PngMimeType => PngSize(data),
        JpegMimeType => JpegSize(data),
        _ => null,
    };

    private static (int Width, int Height)? PngSize(ReadOnlySpan<byte> data)
    {
        if (data.Length < PngHeaderLength || !data.StartsWith(pngSignature) || !data[PngIhdrTypeOffset..PngWidthOffset].SequenceEqual(pngIhdrType))
        {
            return null;
        }

        return Positive(BinaryPrimitives.ReadUInt32BigEndian(data[PngWidthOffset..]), BinaryPrimitives.ReadUInt32BigEndian(data[PngHeightOffset..]));
    }

    // Walks the marker segments up to the first frame header; the scan data after it is never touched.
    private static (int Width, int Height)? JpegSize(ReadOnlySpan<byte> data)
    {
        if (!data.StartsWith(jpegStartOfImage))
        {
            return null;
        }

        var position = jpegStartOfImage.Length;
        while (NextJpegMarker(data, ref position) is { } marker)
        {
            if (marker is JpegTemporary or (>= JpegRestartFirst and <= JpegRestartLast))
            {
                continue;
            }

            if (marker is JpegEndOfImage or JpegStartOfScan || position + JpegLengthSize > data.Length)
            {
                return null;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(data[position..]);
            if (length < JpegLengthSize || position + length > data.Length)
            {
                return null;
            }

            if (IsJpegFrame(marker))
            {
                return JpegFrameSize(data.Slice(position, length));
            }

            position += length;
        }

        return null;
    }

    private static byte? NextJpegMarker(ReadOnlySpan<byte> data, ref int position)
    {
        if (position >= data.Length || data[position] != JpegMarkerPrefix)
        {
            return null;
        }

        while (position < data.Length && data[position] == JpegMarkerPrefix)
        {
            position++;
        }

        return position < data.Length ? data[position++] : null;
    }

    private static bool IsJpegFrame(byte marker) =>
        marker is >= JpegFrameFirst and <= JpegFrameLast and not (JpegHuffmanTable or JpegExtension or JpegArithmeticCoding);

    private static (int Width, int Height)? JpegFrameSize(ReadOnlySpan<byte> segment)
    {
        if (segment.Length < JpegFrameMinLength)
        {
            return null;
        }

        return Positive(BinaryPrimitives.ReadUInt16BigEndian(segment[JpegFrameWidthOffset..]), BinaryPrimitives.ReadUInt16BigEndian(segment[JpegFrameHeightOffset..]));
    }

    private static (int Width, int Height)? Positive(uint width, uint height) =>
        width is > 0 and <= int.MaxValue && height is > 0 and <= int.MaxValue ? ((int)width, (int)height) : null;
}
