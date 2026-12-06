using System.Globalization;
using System.Text;

namespace CGrapher.Pdf.Tests.Parsing;

/// <summary>Splits PDF bytes into values and keywords: numbers, names, strings, arrays, dictionaries, references and operators.</summary>
internal sealed class PdfTestLexer(byte[] data, int position)
{
    private const string Delimiters = "()<>[]{}/%";
    private const string Whitespace = "\0\t\n\f\r ";
    private const string ReferenceKeyword = "R";

    public int Position { get; set; } = position;

    public bool AtEnd
    {
        get
        {
            SkipWhitespace();
            return Position >= data.Length;
        }
    }

    public static bool IsWhitespace(byte value) => Whitespace.Contains((char)value, StringComparison.Ordinal);

    /// <summary>Reads one value; integers followed by "g R" become references, and bare words come back as keywords.</summary>
    public object? ReadValue()
    {
        SkipWhitespace();
        Require(Position < data.Length, "Unexpected end of data.");
        var current = (char)data[Position];
        switch (current)
        {
            case '/':
                return new PdfTestName(ReadName());
            case '(':
                return new PdfTestString(ReadLiteral());
            case '[':
                Position++;
                return ReadArray();
            case '<' when Peek(1) == '<':
                Position += 2;
                return ReadDictionary();
            case '<':
                return new PdfTestString(ReadHex());
            default:
                return ReadNumberOrKeyword();
        }
    }

    public void SkipWhitespace()
    {
        while (Position < data.Length)
        {
            if (data[Position] == '%')
            {
                while (Position < data.Length && data[Position] is not ((byte)'\n' or (byte)'\r'))
                {
                    Position++;
                }

                continue;
            }

            if (!IsWhitespace(data[Position]))
            {
                return;
            }

            Position++;
        }
    }

    public void ExpectKeyword(string keyword)
    {
        var value = ReadValue();
        Require(value is PdfTestKeyword word && word.Value == keyword, $"Expected '{keyword}' at byte {Position}, found {value}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new PdfTestValidationException(message);
        }
    }

    private List<object?> ReadArray()
    {
        var items = new List<object?>();
        while (true)
        {
            SkipWhitespace();
            Require(Position < data.Length, "Unterminated array.");
            if (data[Position] == ']')
            {
                Position++;
                return items;
            }

            items.Add(ReadValue());
        }
    }

    private PdfTestDictionary ReadDictionary()
    {
        var dictionary = new PdfTestDictionary();
        while (true)
        {
            SkipWhitespace();
            Require(Position + 1 < data.Length, "Unterminated dictionary.");
            if (data[Position] == '>' && data[Position + 1] == '>')
            {
                Position += 2;
                return dictionary;
            }

            var key = ReadValue();
            Require(key is PdfTestName, $"Dictionary key at byte {Position} is not a name: {key}.");
            var name = ((PdfTestName)key!).Value;
            Require(!dictionary.ContainsKey(name), $"Dictionary repeats the key /{name}.");
            dictionary[name] = ReadValue();
        }
    }

    private object? ReadNumberOrKeyword()
    {
        var start = Position;
        while (Position < data.Length && !IsWhitespace(data[Position]) && !Delimiters.Contains((char)data[Position], StringComparison.Ordinal))
        {
            Position++;
        }

        Require(Position > start, $"Unexpected byte 0x{data[start]:X2} at {start}.");
        var word = Encoding.ASCII.GetString(data, start, Position - start);
        if (long.TryParse(word, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
        {
            return TryReference(integer) ?? (object)integer;
        }

        if (double.TryParse(word, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var real))
        {
            return real;
        }

        return word switch
        {
            "true" => true,
            "false" => false,
            "null" => null,
            _ => new PdfTestKeyword(word),
        };
    }

    private PdfTestReference? TryReference(long number)
    {
        var saved = Position;
        SkipWhitespace();
        var generationStart = Position;
        while (Position < data.Length && char.IsAsciiDigit((char)data[Position]))
        {
            Position++;
        }

        if (Position > generationStart && Position < data.Length && IsWhitespace(data[Position]))
        {
            var generation = int.Parse(Encoding.ASCII.GetString(data, generationStart, Position - generationStart), CultureInfo.InvariantCulture);
            SkipWhitespace();
            var isReference = Position < data.Length && data[Position] == 'R' && (Position + 1 >= data.Length || IsWhitespace(data[Position + 1]) || Delimiters.Contains((char)data[Position + 1], StringComparison.Ordinal));
            if (isReference)
            {
                Position += ReferenceKeyword.Length;
                return new PdfTestReference((int)number, generation);
            }
        }

        Position = saved;
        return null;
    }

    private string ReadName()
    {
        Position++;
        var bytes = new List<byte>();
        while (Position < data.Length && !IsWhitespace(data[Position]) && !Delimiters.Contains((char)data[Position], StringComparison.Ordinal))
        {
            if (data[Position] == '#')
            {
                bytes.Add(Convert.FromHexString(Encoding.ASCII.GetString(data, Position + 1, 2))[0]);
                Position += 3;
                continue;
            }

            bytes.Add(data[Position++]);
        }

        return Encoding.UTF8.GetString([.. bytes]);
    }

    private byte[] ReadHex()
    {
        Position++;
        var digits = new StringBuilder();
        while (Position < data.Length && data[Position] != '>')
        {
            if (!IsWhitespace(data[Position]))
            {
                digits.Append((char)data[Position]);
            }

            Position++;
        }

        Require(Position < data.Length, "Unterminated hex string.");
        Position++;
        if (digits.Length % 2 == 1)
        {
            digits.Append('0');
        }

        return Convert.FromHexString(digits.ToString());
    }

    private byte[] ReadLiteral()
    {
        Position++;
        var bytes = new List<byte>();
        var depth = 1;
        while (true)
        {
            Require(Position < data.Length, "Unterminated literal string.");
            var value = data[Position++];
            if (value == '\\')
            {
                ReadEscape(bytes);
                continue;
            }

            depth += value == '(' ? 1 : value == ')' ? -1 : 0;
            if (depth == 0)
            {
                return [.. bytes];
            }

            bytes.Add(value);
        }
    }

    private void ReadEscape(List<byte> bytes)
    {
        var escaped = (char)data[Position++];
        if (char.IsAsciiDigit(escaped))
        {
            var octal = escaped - '0';
            for (var i = 0; i < 2 && char.IsAsciiDigit((char)data[Position]); i++)
            {
                octal = (octal * 8) + (data[Position++] - '0');
            }

            bytes.Add((byte)octal);
            return;
        }

        var mapped = escaped switch
        {
            'n' => (byte)'\n',
            'r' => (byte)'\r',
            't' => (byte)'\t',
            'b' => (byte)'\b',
            'f' => (byte)'\f',
            _ => (byte)escaped,
        };
        bytes.Add(mapped);
    }

    private char Peek(int offset) => Position + offset < data.Length ? (char)data[Position + offset] : '\0';
}
