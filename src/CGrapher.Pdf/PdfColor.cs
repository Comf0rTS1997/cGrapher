namespace CGrapher.Pdf;

/// <summary>Opaque DeviceRGB colour with 8-bit channels; transparency is set separately as a fill or stroke alpha.</summary>
public readonly record struct PdfColor(byte R, byte G, byte B)
{
    public static PdfColor Black { get; } = new(0, 0, 0);

    public static PdfColor White { get; } = new(byte.MaxValue, byte.MaxValue, byte.MaxValue);
}
