namespace CGrapher.Pdf;

/// <summary>A PDF value that can serialise itself; indirect objects wrap one of these.</summary>
internal abstract class PdfObject
{
    public abstract void WriteTo(PdfByteWriter writer);
}

/// <summary>A name such as /Type.</summary>
internal sealed class PdfName(string value) : PdfObject
{
    public string Value { get; } = value;

    public override void WriteTo(PdfByteWriter writer) => writer.Name(Value);
}

/// <summary>An integer number.</summary>
internal sealed class PdfInteger(long value) : PdfObject
{
    public long Value { get; } = value;

    public override void WriteTo(PdfByteWriter writer) => writer.Integer(Value);
}

/// <summary>A real number written with at most the given decimals.</summary>
internal sealed class PdfReal(double value, int decimals) : PdfObject
{
    public double Value { get; } = value;

    public override void WriteTo(PdfByteWriter writer) => writer.Real(Value, decimals);
}

/// <summary>A boolean.</summary>
internal sealed class PdfBoolean(bool value) : PdfObject
{
    private const string TrueKeyword = "true";
    private const string FalseKeyword = "false";

    public override void WriteTo(PdfByteWriter writer) => writer.Ascii(value ? TrueKeyword : FalseKeyword);
}

/// <summary>A string of bytes, written as a literal or as hex digits.</summary>
internal sealed class PdfString(byte[] bytes, bool hex) : PdfObject
{
    public override void WriteTo(PdfByteWriter writer)
    {
        if (hex)
        {
            writer.HexString(bytes);
            return;
        }

        writer.LiteralString(bytes);
    }
}

/// <summary>A reference to an indirect object, written as "n 0 R".</summary>
internal sealed class PdfReference(int number) : PdfObject
{
    private const string Suffix = " 0 R";

    public int Number { get; } = number;

    public override void WriteTo(PdfByteWriter writer) => writer.Integer(Number).Ascii(Suffix);
}
