using System.Buffers;
using System.Globalization;

namespace CGrapher.Pdf;

/// <summary>Appends PDF tokens as bytes to a growable buffer; numbers are written in plain decimal notation.</summary>
internal sealed class PdfByteWriter
{
    /// <summary>Largest magnitude a number may have; PDF readers handle nothing near it, and plain notation stays short.</summary>
    public const double MaxMagnitude = 1e15;

    private const int MaxNumberBytes = 40;
    private const int MaxDecimals = 8;
    private const byte SpaceByte = (byte)' ';
    private const byte LineFeed = (byte)'\n';
    private const byte NameStart = (byte)'/';
    private const byte HexStart = (byte)'<';
    private const byte HexEnd = (byte)'>';
    private const byte LiteralStart = (byte)'(';
    private const byte LiteralEnd = (byte)')';
    private const byte Escape = (byte)'\\';
    private const byte NameEscape = (byte)'#';
    private const byte FirstRegular = (byte)'!';
    private const byte LastRegular = (byte)'~';
    private const string Delimiters = "()<>[]{}/%#";
    private const string HexDigits = "0123456789ABCDEF";
    private const int OctalDigits = 3;
    private const int OctalBase = 8;

    private static readonly string[] decimalFormats = Enumerable.Range(0, MaxDecimals + 1)
        .Select(decimals => decimals == 0 ? "0" : "0." + new string('#', decimals))
        .ToArray();

    private readonly ArrayBufferWriter<byte> buffer;

    public PdfByteWriter()
        : this(0)
    {
    }

    public PdfByteWriter(int initialCapacity)
    {
        buffer = initialCapacity > 0 ? new ArrayBufferWriter<byte>(initialCapacity) : new ArrayBufferWriter<byte>();
    }

    public int Length => buffer.WrittenCount;

    public ReadOnlySpan<byte> WrittenSpan => buffer.WrittenSpan;

    public void Clear() => buffer.Clear();

    public byte[] ToArray() => buffer.WrittenSpan.ToArray();

    /// <summary>Appends ASCII text such as an operator or keyword.</summary>
    public PdfByteWriter Ascii(string text)
    {
        var span = buffer.GetSpan(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            span[i] = checked((byte)text[i]);
        }

        buffer.Advance(text.Length);
        return this;
    }

    public PdfByteWriter Bytes(ReadOnlySpan<byte> bytes)
    {
        buffer.Write(bytes);
        return this;
    }

    public PdfByteWriter Byte(byte value)
    {
        buffer.GetSpan(1)[0] = value;
        buffer.Advance(1);
        return this;
    }

    public PdfByteWriter Space() => Byte(SpaceByte);

    public PdfByteWriter NewLine() => Byte(LineFeed);

    public PdfByteWriter Integer(long value)
    {
        var span = buffer.GetSpan(MaxNumberBytes);
        value.TryFormat(span, out var written, default, CultureInfo.InvariantCulture);
        buffer.Advance(written);
        return this;
    }

    /// <summary>Appends a real rounded to the given decimals without exponent or negative zero; non-finite or huge values throw.</summary>
    public PdfByteWriter Real(double value, int decimals)
    {
        if (!double.IsFinite(value) || Math.Abs(value) >= MaxMagnitude)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "PDF numbers must be finite and smaller than 1e15 in magnitude.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(decimals);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(decimals, MaxDecimals);
        var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        if (rounded == 0)
        {
            rounded = 0;
        }

        var span = buffer.GetSpan(MaxNumberBytes);
        rounded.TryFormat(span, out var written, decimalFormats[decimals], CultureInfo.InvariantCulture);
        buffer.Advance(written);
        return this;
    }

    /// <summary>Appends a name object; bytes outside the regular characters are written as #xx escapes.</summary>
    public PdfByteWriter Name(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        Byte(NameStart);
        foreach (var value in System.Text.Encoding.UTF8.GetBytes(name))
        {
            if (value >= FirstRegular && value <= LastRegular && !Delimiters.Contains((char)value, StringComparison.Ordinal))
            {
                Byte(value);
                continue;
            }

            Byte(NameEscape).Byte((byte)HexDigits[value >> 4]).Byte((byte)HexDigits[value & 0xF]);
        }

        return this;
    }

    public PdfByteWriter HexString(ReadOnlySpan<byte> bytes)
    {
        Byte(HexStart);
        HexDigitsOf(bytes);
        return Byte(HexEnd);
    }

    private PdfByteWriter HexDigitsOf(ReadOnlySpan<byte> bytes)
    {
        var span = buffer.GetSpan(bytes.Length * 2);
        for (var i = 0; i < bytes.Length; i++)
        {
            span[2 * i] = (byte)HexDigits[bytes[i] >> 4];
            span[(2 * i) + 1] = (byte)HexDigits[bytes[i] & 0xF];
        }

        buffer.Advance(bytes.Length * 2);
        return this;
    }

    /// <summary>Appends a literal string, escaping parentheses, backslashes and bytes outside printable ASCII.</summary>
    public PdfByteWriter LiteralString(ReadOnlySpan<byte> bytes)
    {
        Byte(LiteralStart);
        foreach (var value in bytes)
        {
            if (value is LiteralStart or LiteralEnd or Escape)
            {
                Byte(Escape).Byte(value);
            }
            else if (value is < (byte)' ' or > LastRegular)
            {
                Byte(Escape).Octal(value);
            }
            else
            {
                Byte(value);
            }
        }

        return Byte(LiteralEnd);
    }

    private PdfByteWriter Octal(byte value)
    {
        Span<byte> digits = stackalloc byte[OctalDigits];
        var remaining = (int)value;
        for (var i = OctalDigits - 1; i >= 0; i--)
        {
            digits[i] = (byte)('0' + (remaining % OctalBase));
            remaining /= OctalBase;
        }

        return Bytes(digits);
    }
}
