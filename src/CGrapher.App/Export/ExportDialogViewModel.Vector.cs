using CGrapher.Core.Export;

namespace CGrapher.App.Export;

public sealed partial class ExportDialogViewModel
{
    private static readonly ExportTextMode[] textModes = [ExportTextMode.Text, ExportTextMode.Outlines];
    private static readonly ExportPdfPageSize[] pageSizes = [ExportPdfPageSize.FitToDiagram, ExportPdfPageSize.A4, ExportPdfPageSize.A3, ExportPdfPageSize.Letter, ExportPdfPageSize.Legal];
    private static readonly ExportPdfOrientation[] orientations = [ExportPdfOrientation.Auto, ExportPdfOrientation.Portrait, ExportPdfOrientation.Landscape];

    public double MinMarginMm => ExportPdfOptions.MinMarginMm;

    public double MaxMarginMm => ExportPdfOptions.MaxMarginMm;

    public int SvgTextIndex
    {
        get => Array.IndexOf(textModes, options.Svg.TextMode);
        set => Choose(textModes, value, options.Svg.TextMode, mode => UpdateSvg(svg => svg with { TextMode = mode }));
    }

    public bool SvgEmbedImages
    {
        get => options.Svg.EmbedImages;
        set
        {
            if (value != options.Svg.EmbedImages)
            {
                UpdateSvg(svg => svg with { EmbedImages = value });
            }
        }
    }

    public bool SvgIncludeBackground
    {
        get => options.Svg.IncludeBackground;
        set
        {
            if (value != options.Svg.IncludeBackground)
            {
                UpdateSvg(svg => svg with { IncludeBackground = value });
            }
        }
    }

    public int PageSizeIndex
    {
        get => Array.IndexOf(pageSizes, options.Pdf.PageSize);
        set => Choose(pageSizes, value, options.Pdf.PageSize, size => UpdatePdf(pdf => pdf with { PageSize = size }));
    }

    /// <summary>Gets whether the page has a size of its own, which orientation and fitting apply to.</summary>
    public bool IsFixedPage => options.Pdf.PageSize != ExportPdfPageSize.FitToDiagram;

    public int OrientationIndex
    {
        get => Array.IndexOf(orientations, options.Pdf.Orientation);
        set => Choose(orientations, value, options.Pdf.Orientation, orientation => UpdatePdf(pdf => pdf with { Orientation = orientation }));
    }

    public double MarginMm
    {
        get => options.Pdf.MarginMm;
        set => ChangeNumber(value, options.Pdf.MarginMm, margin => UpdatePdf(pdf => pdf with { MarginMm = margin }));
    }

    public bool FitToPage
    {
        get => options.Pdf.FitToPage;
        set
        {
            if (value != options.Pdf.FitToPage)
            {
                UpdatePdf(pdf => pdf with { FitToPage = value });
            }
        }
    }

    public int PdfTextIndex
    {
        get => Array.IndexOf(textModes, options.Pdf.TextMode);
        set => Choose(textModes, value, options.Pdf.TextMode, mode => UpdatePdf(pdf => pdf with { TextMode = mode }));
    }

    /// <summary>Gets or sets the PDF title; empty falls back to the document name.</summary>
    public string PdfTitle
    {
        get => options.Pdf.Title ?? string.Empty;
        set
        {
            var title = string.IsNullOrEmpty(value) ? null : value;
            if (title != options.Pdf.Title)
            {
                UpdatePdf(pdf => pdf with { Title = title });
            }
        }
    }

    private void UpdateSvg(Func<ExportSvgOptions, ExportSvgOptions> change) => Update(options with { Svg = change(options.Svg) });

    private void UpdatePdf(Func<ExportPdfOptions, ExportPdfOptions> change) => Update(options with { Pdf = change(options.Pdf) });
}
