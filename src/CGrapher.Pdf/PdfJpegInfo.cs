using System.Buffers.Binary;

namespace CGrapher.Pdf;

/// <summary>Frame header facts of a JPEG that PDF's DCTDecode filter can show as it is: baseline or progressive, 8 bits, gray, RGB or CMYK.</summary>
public sealed record PdfJpegInfo(int Width, int Height, int Components, bool HasAdobeMarker)
{
    private const byte MarkerPrefix = 0xFF;
    private const byte StartOfImage = 0xD8;
    private const byte EndOfImage = 0xD9;
    private const byte StartOfScan = 0xDA;
    private const byte Baseline = 0xC0;
    private const byte ExtendedSequential = 0xC1;
    private const byte Progressive = 0xC2;
    private const byte HuffmanTable = 0xC4;
    private const byte ArithmeticConditioning = 0xCC;
    private const byte FirstFrame = 0xC0;
    private const byte LastFrame = 0xCF;
    private const byte Adobe = 0xEE;
    private const byte FirstRestart = 0xD0;
    private const byte LastRestart = 0xD7;
    private const byte Temporary = 0x01;
    private const int MarkerLength = 2;
    private const int LengthBytes = 2;
    private const int FrameHeaderLength = 6;
    private const int SupportedPrecision = 8;
    private const int Gray = 1;
    private const int Rgb = 3;
    private const int Cmyk = 4;

    private static readonly byte[] adobeSignature = "Adobe"u8.ToArray();

    /// <summary>PDF colour space name for the component count.</summary>
    internal string ColorSpace => Components switch
    {
        Gray => PdfNames.DeviceGray,
        Rgb => PdfNames.DeviceRgb,
        _ => PdfNames.DeviceCmyk,
    };

    /// <summary>Adobe applications store CMYK JPEGs inverted, which the image's decode array undoes.</summary>
    internal bool IsInvertedCmyk => Components == Cmyk && HasAdobeMarker;

    /// <summary>Reads the markers up to the first scan; throws <see cref="PdfImageFormatException"/> for data that is not a JPEG DCTDecode can pass through.</summary>
    public static PdfJpegInfo Read(ReadOnlySpan<byte> data)
    {
        if (data.Length < MarkerLength * 2 || data[0] != MarkerPrefix || data[1] != StartOfImage)
        {
            throw new PdfImageFormatException("The data is not a JPEG: it does not start with a start-of-image marker.");
        }

        PdfJpegInfo? frame = null;
        var adobe = false;
        var position = MarkerLength;
        while (true)
        {
            var marker = NextMarker(data, ref position);
            if (marker == StartOfScan || marker == EndOfImage)
            {
                break;
            }

            if (marker is Temporary or >= FirstRestart and <= LastRestart)
            {
                continue;
            }

            var segment = Segment(data, position, marker);
            adobe |= marker == Adobe && segment.StartsWith(adobeSignature);
            if (IsFrame(marker))
            {
                frame = ReadFrame(marker, segment);
            }

            position += LengthBytes + segment.Length;
        }

        return frame is null
            ? throw new PdfImageFormatException("The JPEG has no frame header before its image data.")
            : frame with { HasAdobeMarker = adobe };
    }

    private static byte NextMarker(ReadOnlySpan<byte> data, ref int position)
    {
        if (position >= data.Length || data[position] != MarkerPrefix)
        {
            throw new PdfImageFormatException($"The JPEG is malformed: expected a marker at byte {position}.");
        }

        // Any number of 0xFF fill bytes may come before the marker code.
        while (position < data.Length && data[position] == MarkerPrefix)
        {
            position++;
        }

        if (position >= data.Length)
        {
            throw new PdfImageFormatException("The JPEG ends inside a marker.");
        }

        return data[position++];
    }

    private static ReadOnlySpan<byte> Segment(ReadOnlySpan<byte> data, int position, byte marker)
    {
        if (position + LengthBytes > data.Length)
        {
            throw new PdfImageFormatException($"The JPEG ends inside the length of marker 0x{marker:X2}.");
        }

        var length = BinaryPrimitives.ReadUInt16BigEndian(data[position..]);
        if (length < LengthBytes || position + length > data.Length)
        {
            throw new PdfImageFormatException($"The JPEG marker 0x{marker:X2} at byte {position} has a length that does not fit the data.");
        }

        return data.Slice(position + LengthBytes, length - LengthBytes);
    }

    // C4 and CC share the frame range but are tables.
    private static bool IsFrame(byte marker) => marker is >= FirstFrame and <= LastFrame and not HuffmanTable and not ArithmeticConditioning;

    private static PdfJpegInfo ReadFrame(byte marker, ReadOnlySpan<byte> segment)
    {
        if (marker is not (Baseline or ExtendedSequential or Progressive))
        {
            throw new PdfImageFormatException($"The JPEG uses a coding process (marker 0x{marker:X2}) that PDF viewers cannot decode; only baseline and progressive Huffman JPEGs pass through.");
        }

        if (segment.Length < FrameHeaderLength)
        {
            throw new PdfImageFormatException("The JPEG frame header is truncated.");
        }

        var precision = segment[0];
        var height = BinaryPrimitives.ReadUInt16BigEndian(segment[1..]);
        var width = BinaryPrimitives.ReadUInt16BigEndian(segment[3..]);
        var components = segment[5];
        if (precision != SupportedPrecision)
        {
            throw new PdfImageFormatException($"The JPEG has {precision}-bit samples; only 8-bit JPEGs pass through.");
        }

        if (width == 0 || height == 0)
        {
            throw new PdfImageFormatException("The JPEG frame header gives no image size.");
        }

        if (components is not (Gray or Rgb or Cmyk))
        {
            throw new PdfImageFormatException($"The JPEG has {components} colour components; only 1, 3 or 4 pass through.");
        }

        return new PdfJpegInfo(width, height, components, false);
    }
}
