namespace CGrapher.Pdf;

/// <summary>A PDF 1.7 document built in memory: pages, fonts, images and forms, written once by <see cref="Save"/>.</summary>
public sealed class PdfDocument
{
    /// <summary>Longest page side PDF viewers accept, 200 inches in points.</summary>
    public const double MaxPageSide = 14400;

    private readonly PdfDocumentInfo info;
    private readonly PdfReference catalog;
    private readonly PdfReference pageTree;
    private readonly List<PdfPage> pages = [];
    private readonly List<PdfForm> forms = [];
    private readonly List<PdfFont> fonts = [];
    private bool saved;

    public PdfDocument(PdfDocumentInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        this.info = info;
        ExtGStates = new PdfExtGStates(Objects);
        catalog = Objects.Reserve();
        pageTree = Objects.Reserve();
    }

    public IReadOnlyList<PdfPage> Pages => pages;

    internal PdfObjectTable Objects { get; } = new();

    internal PdfExtGStates ExtGStates { get; }

    /// <summary>Adds a page of the given size in points.</summary>
    public PdfPage AddPage(double width, double height)
    {
        EnsureOpen();
        RequirePageSide(width, nameof(width));
        RequirePageSide(height, nameof(height));
        var page = new PdfPage(this, Objects.Reserve(), width, height);
        pages.Add(page);
        return page;
    }

    /// <summary>Adds a form whose bounding box runs from (0, 0) to the given size.</summary>
    public PdfForm AddForm(double width, double height)
    {
        EnsureOpen();
        RequirePositive(width, nameof(width));
        RequirePositive(height, nameof(height));
        var form = new PdfForm(this, Objects.Reserve(), width, height);
        forms.Add(form);
        return form;
    }

    /// <summary>Adds a TrueType font that embeds the glyphs drawn with it; throws <see cref="PdfFontEmbeddingException"/> when its licence forbids embedding.</summary>
    public PdfFont AddFont(PdfTrueTypeFont program)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(program);
        if (!program.Embedding.AllowsEmbedding())
        {
            throw new PdfFontEmbeddingException($"The font {program.PostScriptName} may not be embedded: its embedding permission is {program.Embedding}.");
        }

        var font = new PdfFont(this, program);
        fonts.Add(font);
        return font;
    }

    /// <summary>Adds a JPEG that viewers decode themselves; throws <see cref="PdfImageFormatException"/> when DCTDecode cannot show it.</summary>
    public PdfImage AddJpeg(ReadOnlyMemory<byte> jpeg, bool interpolate)
    {
        EnsureOpen();
        var jpegInfo = PdfJpegInfo.Read(jpeg.Span);
        var reference = Objects.Add(PdfImageObjects.Jpeg(jpegInfo, jpeg.Span, interpolate));
        return new PdfImage(this, reference, jpegInfo.Width, jpegInfo.Height);
    }

    /// <summary>Adds decoded pixels, compressed losslessly, with a soft mask when they have alpha.</summary>
    public PdfImage AddImage(PdfPixelImage image, bool interpolate)
    {
        EnsureOpen();
        ArgumentNullException.ThrowIfNull(image);
        var mask = image.HasAlpha ? Objects.Add(PdfImageObjects.Mask(image, interpolate)) : null;
        var reference = Objects.Add(PdfImageObjects.Pixels(image, mask, interpolate));
        return new PdfImage(this, reference, image.Width, image.Height);
    }

    /// <summary>Writes the finished document to the stream, which stays open; a document can be saved once.</summary>
    public void Save(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        EnsureOpen();
        if (pages.Count == 0)
        {
            throw new InvalidOperationException("A PDF needs at least one page.");
        }

        saved = true;
        WriteObjects();
        PdfFileWriter.Write(output, Objects, catalog, Objects.Add(info.ToDictionary()));
    }

    private static void RequirePositive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0)
        {
            throw new ArgumentOutOfRangeException(name, value, "The size must be a positive finite number.");
        }
    }

    private static void RequirePageSide(double value, string name)
    {
        RequirePositive(value, name);
        if (value > MaxPageSide)
        {
            throw new ArgumentOutOfRangeException(name, value, $"Page sides may be at most {MaxPageSide} points.");
        }
    }

    private void WriteObjects()
    {
        var kids = new PdfArray();
        for (var i = 0; i < pages.Count; i++)
        {
            pages[i].Finish(Objects, pageTree, i + 1);
            kids.Add(pages[i].Reference);
        }

        forms.ForEach(form => form.Finish(Objects));
        fonts.ForEach(font => font.Finish(Objects));
        Objects.Set(pageTree, new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.Pages)
            .Add(PdfNames.Kids, kids)
            .AddInteger(PdfNames.Count, pages.Count));

        // Viewers then show the title instead of the file name.
        var preferences = new PdfDictionary().Add(PdfNames.DisplayDocTitle, new PdfBoolean(true));
        Objects.Set(catalog, new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.Catalog)
            .Add(PdfNames.Pages, pageTree)
            .Add(PdfNames.ViewerPreferences, preferences));
    }

    private void EnsureOpen()
    {
        if (saved)
        {
            throw new InvalidOperationException("The document has already been saved.");
        }
    }
}
