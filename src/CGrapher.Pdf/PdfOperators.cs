namespace CGrapher.Pdf;

/// <summary>Content stream operators this writer emits.</summary>
internal static class PdfOperators
{
    public const string SaveState = "q";
    public const string RestoreState = "Q";
    public const string ConcatMatrix = "cm";
    public const string LineWidth = "w";
    public const string LineCap = "J";
    public const string LineJoin = "j";
    public const string MiterLimit = "M";
    public const string Dash = "d";
    public const string FillRgb = "rg";
    public const string StrokeRgb = "RG";
    public const string GraphicsState = "gs";
    public const string MoveTo = "m";
    public const string LineTo = "l";
    public const string CurveTo = "c";
    public const string ClosePath = "h";
    public const string Rectangle = "re";
    public const string Fill = "f";
    public const string FillEvenOdd = "f*";
    public const string Stroke = "S";
    public const string FillStroke = "B";
    public const string FillStrokeEvenOdd = "B*";
    public const string EndPath = "n";
    public const string Clip = "W";
    public const string ClipEvenOdd = "W*";
    public const string PaintXObject = "Do";
    public const string BeginText = "BT";
    public const string EndText = "ET";
    public const string TextFont = "Tf";
    public const string TextMatrix = "Tm";
    public const string ShowText = "Tj";
    public const string TextRenderMode = "Tr";
}
