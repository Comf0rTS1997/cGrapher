namespace CGrapher.Core.Export;

/// <summary>Settings of PDF exports.</summary>
public sealed record ExportPdfOptions
{
    public const double MinMarginMm = 0;

    public const double MaxMarginMm = 50;

    public const double DefaultMarginMm = 10;

    public ExportPdfPageSize PageSize { get; init; } = ExportPdfPageSize.FitToDiagram;

    /// <summary>Orientation of fixed page sizes; FitToDiagram ignores it.</summary>
    public ExportPdfOrientation Orientation { get; init; } = ExportPdfOrientation.Auto;

    /// <summary>Margin on every side of the page in millimetres.</summary>
    public double MarginMm { get; init; } = DefaultMarginMm;

    /// <summary>Scales the diagram to fill the printable area of a fixed page; off prints it at actual size (96 world units per inch).</summary>
    public bool FitToPage { get; init; } = true;

    public ExportTextMode TextMode { get; init; } = ExportTextMode.Text;

    /// <summary>Document title, or null to use the document name.</summary>
    public string? Title { get; init; }

    /// <summary>Title to write into the PDF: the chosen title, else the document name.</summary>
    public string ResolveTitle(string documentName)
    {
        ArgumentNullException.ThrowIfNull(documentName);
        return string.IsNullOrWhiteSpace(Title) ? documentName : Title;
    }

    internal void Validate(List<ExportProblem> problems)
    {
        ExportProblems.CheckDefined(problems, PageSize, ExportProblemSetting.PdfPageSize);
        ExportProblems.CheckDefined(problems, Orientation, ExportProblemSetting.PdfOrientation);
        ExportProblems.CheckRange(problems, MarginMm, MinMarginMm, MaxMarginMm, ExportProblemSetting.PdfMargins, ExportProblemUnit.Millimetres);
        ExportProblems.CheckDefined(problems, TextMode, ExportProblemSetting.PdfTextMode);
    }
}
