namespace CGrapher.Pdf;

/// <summary>A page of the document; its canvas starts at the top-left corner, in points, with y pointing down.</summary>
public sealed class PdfPage
{
    internal PdfPage(PdfDocument document, PdfReference reference, double width, double height)
    {
        Reference = reference;
        Width = width;
        Height = height;
        Canvas = new PdfCanvas(document, PdfGraphicsState.PageDefaults);
        Canvas.Transform(PdfMatrix.TopLeftOrigin(height));
    }

    public double Width { get; }

    public double Height { get; }

    public PdfCanvas Canvas { get; }

    internal PdfReference Reference { get; }

    internal void Finish(PdfObjectTable objects, PdfReference parent, int number)
    {
        Canvas.EnsureFinished($"Page {number}");
        var contents = objects.Add(PdfStream.Compressed(new PdfDictionary(), Canvas.Content));
        var mediaBox = new PdfArray()
            .AddInteger(0)
            .AddInteger(0)
            .AddReal(Width, PdfCanvas.CoordinateDecimals)
            .AddReal(Height, PdfCanvas.CoordinateDecimals);
        var page = new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.Page)
            .Add(PdfNames.Parent, parent)
            .Add(PdfNames.MediaBox, mediaBox)
            .Add(PdfNames.Resources, Canvas.Resources.ToDictionary())
            .Add(PdfNames.Contents, contents);
        objects.Set(Reference, page);
    }
}
