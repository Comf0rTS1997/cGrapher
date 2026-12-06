namespace CGrapher.Pdf;

/// <summary>A form XObject: content drawn once and stamped wherever the canvas draws the form; it inherits the state of the drawing canvas.</summary>
public sealed class PdfForm
{
    private readonly PdfDocument owner;

    internal PdfForm(PdfDocument owner, PdfReference reference, double width, double height)
    {
        this.owner = owner;
        Reference = reference;
        Width = width;
        Height = height;
        Canvas = new PdfCanvas(owner, PdfGraphicsState.Unknown);
    }

    /// <summary>Gets the width of the bounding box, which clips the form's content.</summary>
    public double Width { get; }

    public double Height { get; }

    public PdfCanvas Canvas { get; }

    internal PdfReference Reference { get; }

    internal void EnsureOwner(PdfDocument document)
    {
        if (!ReferenceEquals(owner, document))
        {
            throw new ArgumentException("The form belongs to another document.");
        }
    }

    internal void Finish(PdfObjectTable objects)
    {
        Canvas.EnsureFinished("A form");
        var box = new PdfArray()
            .AddInteger(0)
            .AddInteger(0)
            .AddReal(Width, PdfCanvas.CoordinateDecimals)
            .AddReal(Height, PdfCanvas.CoordinateDecimals);
        var dictionary = new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.XObject)
            .AddName(PdfNames.Subtype, PdfNames.Form)
            .Add(PdfNames.BBox, box)
            .Add(PdfNames.Resources, Canvas.Resources.ToDictionary());
        objects.Set(Reference, PdfStream.Compressed(dictionary, Canvas.Content));
    }
}
