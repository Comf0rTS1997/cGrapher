namespace CGrapher.Pdf;

/// <summary>Shape at the ends of open subpaths and dashes; values are the PDF line cap codes.</summary>
public enum PdfLineCap
{
    Butt = 0,
    Round = 1,
    Square = 2,
}

/// <summary>Shape at stroke corners; values are the PDF line join codes.</summary>
public enum PdfLineJoin
{
    Miter = 0,
    Round = 1,
    Bevel = 2,
}

/// <summary>Rule deciding which points a fill or clip covers.</summary>
public enum PdfFillRule
{
    NonZero,
    EvenOdd,
}
