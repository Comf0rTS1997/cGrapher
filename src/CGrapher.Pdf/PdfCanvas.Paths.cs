namespace CGrapher.Pdf;

/// <summary>Path construction and painting.</summary>
public sealed partial class PdfCanvas
{
    /// <summary>Control point distance, as a fraction of the radius, of the cubic closest to a quarter circle.</summary>
    internal const double Kappa = 0.5522847498307936;

    private const double Half = .5;

    private bool hasCurrentPoint;

    /// <summary>Starts a new subpath at the point.</summary>
    public void MoveTo(double x, double y)
    {
        Point(x, y);
        Operator(PdfOperators.MoveTo);
        pathOpen = true;
        hasCurrentPoint = true;
    }

    public void LineTo(double x, double y)
    {
        EnsureCurrentPoint(nameof(LineTo));
        Point(x, y);
        Operator(PdfOperators.LineTo);
    }

    /// <summary>Appends a cubic Bézier curve from the current point through two control points to the end point.</summary>
    public void CurveTo(double x1, double y1, double x2, double y2, double x3, double y3)
    {
        EnsureCurrentPoint(nameof(CurveTo));
        Point(x1, y1);
        Point(x2, y2);
        Point(x3, y3);
        Operator(PdfOperators.CurveTo);
    }

    /// <summary>Closes the current subpath with a straight line back to its start.</summary>
    public void ClosePath()
    {
        EnsureCurrentPoint(nameof(ClosePath));
        Operator(PdfOperators.ClosePath);
    }

    /// <summary>Appends a closed rectangle starting at its (x, y) corner and running along its width first.</summary>
    public void AppendRectangle(double x, double y, double width, double height)
    {
        Point(x, y);
        Point(width, height);
        Operator(PdfOperators.Rectangle);
        pathOpen = true;
        hasCurrentPoint = true;
    }

    /// <summary>Appends a closed rectangle with every corner rounded by the radius, shrunk to half the shorter side when larger; it starts where the top edge leaves the top-left corner and runs clockwise on screen.</summary>
    public void AppendRoundedRectangle(double x, double y, double width, double height, double radius)
    {
        RequireNonNegative(width, nameof(width));
        RequireNonNegative(height, nameof(height));
        RequireNonNegative(radius, nameof(radius));
        var r = Math.Min(radius, Math.Min(width * Half, height * Half));
        if (r == 0)
        {
            AppendRectangle(x, y, width, height);
            return;
        }

        var (right, bottom, k) = (x + width, y + height, r * Kappa);
        MoveTo(x + r, y);
        LineTo(right - r, y);
        CurveTo(right - r + k, y, right, y + r - k, right, y + r);
        LineTo(right, bottom - r);
        CurveTo(right, bottom - r + k, right - r + k, bottom, right - r, bottom);
        LineTo(x + r, bottom);
        CurveTo(x + r - k, bottom, x, bottom - r + k, x, bottom - r);
        LineTo(x, y + r);
        CurveTo(x, y + r - k, x + r - k, y, x + r, y);
        ClosePath();
    }

    /// <summary>Appends a closed ellipse as four cubic curves, starting at its rightmost point.</summary>
    public void AppendEllipse(double centerX, double centerY, double radiusX, double radiusY)
    {
        RequireNonNegative(radiusX, nameof(radiusX));
        RequireNonNegative(radiusY, nameof(radiusY));
        var (kx, ky) = (radiusX * Kappa, radiusY * Kappa);
        MoveTo(centerX + radiusX, centerY);
        CurveTo(centerX + radiusX, centerY + ky, centerX + kx, centerY + radiusY, centerX, centerY + radiusY);
        CurveTo(centerX - kx, centerY + radiusY, centerX - radiusX, centerY + ky, centerX - radiusX, centerY);
        CurveTo(centerX - radiusX, centerY - ky, centerX - kx, centerY - radiusY, centerX, centerY - radiusY);
        CurveTo(centerX + kx, centerY - radiusY, centerX + radiusX, centerY - ky, centerX + radiusX, centerY);
        ClosePath();
    }

    /// <summary>Fills the path, closing open subpaths, and ends it.</summary>
    public void Fill(PdfFillRule rule) => Paint(rule == PdfFillRule.EvenOdd ? PdfOperators.FillEvenOdd : PdfOperators.Fill, nameof(Fill));

    /// <summary>Strokes the path with the current stroke colour and style, and ends it.</summary>
    public void Stroke() => Paint(PdfOperators.Stroke, nameof(Stroke));

    /// <summary>Fills and then strokes the path as one object; with a translucent stroke the fill does not show through it, so paint separately then.</summary>
    public void FillAndStroke(PdfFillRule rule) =>
        Paint(rule == PdfFillRule.EvenOdd ? PdfOperators.FillStrokeEvenOdd : PdfOperators.FillStroke, nameof(FillAndStroke));

    /// <summary>Intersects the clip with the path and ends the path without painting it; restore the state to undo the clip.</summary>
    public void Clip(PdfFillRule rule)
    {
        EnsurePath(nameof(Clip));
        Operator(rule == PdfFillRule.EvenOdd ? PdfOperators.ClipEvenOdd : PdfOperators.Clip);
        EndPath();
    }

    /// <summary>Ends the path without painting it.</summary>
    public void EndPath() => Paint(PdfOperators.EndPath, nameof(EndPath));

    private void Paint(string paintOperator, string operation)
    {
        EnsurePath(operation);
        Operator(paintOperator);
        pathOpen = false;
        hasCurrentPoint = false;
    }

    private void EnsurePath(string operation)
    {
        if (!pathOpen)
        {
            throw new InvalidOperationException($"{operation} needs a path; start one with MoveTo or an Append method.");
        }
    }

    private void EnsureCurrentPoint(string operation)
    {
        if (!hasCurrentPoint)
        {
            throw new InvalidOperationException($"{operation} needs a current point; start the subpath with MoveTo.");
        }
    }

    private void Point(double x, double y)
    {
        Operand(x, CoordinateDecimals);
        Operand(y, CoordinateDecimals);
    }
}
