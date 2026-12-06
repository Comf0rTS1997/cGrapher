using CGrapher.Pdf.Tests.Parsing;
using CGrapher.Pdf.Tests.Support;

namespace CGrapher.Pdf.Tests;

public sealed class PdfCanvasTests
{
    [Fact]
    public void PathOperatorsAreWrittenInOrder()
    {
        var operations = Draw(canvas =>
        {
            canvas.MoveTo(1, 2);
            canvas.LineTo(3.25, 4);
            canvas.CurveTo(5, 6, 7, 8, 9, 10);
            canvas.ClosePath();
            canvas.Fill(PdfFillRule.EvenOdd);
        });

        Assert.Equal(["m", "l", "c", "h", "f*"], operations.Operators());
        Assert.Equal("1 2 m", operations[0].ToString());
        Assert.Equal("3.25 4 l", operations[1].ToString());
        Assert.Equal("5 6 7 8 9 10 c", operations[2].ToString());
    }

    [Theory]
    [InlineData(PdfFillRule.NonZero, "f")]
    [InlineData(PdfFillRule.EvenOdd, "f*")]
    public void FillRulesPickTheirOperators(PdfFillRule rule, string paint)
    {
        var operations = Draw(canvas =>
        {
            canvas.AppendRectangle(0, 0, 10, 10);
            canvas.Fill(rule);
        });

        Assert.Equal(["re", paint], operations.Operators());
    }

    [Fact]
    public void StrokeAndFillAndStrokeEndThePath()
    {
        var operations = Draw(canvas =>
        {
            canvas.AppendRectangle(0, 0, 10, 10);
            canvas.Stroke();
            canvas.AppendRectangle(0, 0, 10, 10);
            canvas.FillAndStroke(PdfFillRule.NonZero);
            canvas.AppendRectangle(0, 0, 10, 10);
            canvas.EndPath();
        });

        Assert.Equal(["re", "S", "re", "B", "re", "n"], operations.Operators());
    }

    [Fact]
    public void RoundedRectangleStartsOnTheTopEdgeWithFourCorners()
    {
        var operations = Draw(canvas =>
        {
            canvas.AppendRoundedRectangle(10, 20, 100, 50, 8);
            canvas.Fill(PdfFillRule.NonZero);
        });

        Assert.Equal(["m", "l", "c", "l", "c", "l", "c", "l", "c", "h", "f"], operations.Operators());
        Assert.Equal("18 20 m", operations[0].ToString());
        Assert.Equal(110, operations[2].Number(4));
        Assert.Equal(28, operations[2].Number(5));
    }

    [Fact]
    public void RoundedRectangleRadiusShrinksToHalfTheShorterSide()
    {
        var operations = Draw(canvas =>
        {
            canvas.AppendRoundedRectangle(0, 0, 40, 10, 50);
            canvas.Fill(PdfFillRule.NonZero);
        });

        Assert.Equal("5 0 m", operations[0].ToString());
    }

    [Fact]
    public void RoundedRectangleWithoutRadiusIsARectangle()
    {
        var operations = Draw(canvas =>
        {
            canvas.AppendRoundedRectangle(1, 2, 3, 4, 0);
            canvas.Fill(PdfFillRule.NonZero);
        });

        Assert.Equal("1 2 3 4 re", operations[0].ToString());
    }

    [Fact]
    public void EllipseIsFourCurvesFromItsRightmostPoint()
    {
        var operations = Draw(canvas =>
        {
            canvas.AppendEllipse(50, 40, 20, 10);
            canvas.Fill(PdfFillRule.NonZero);
        });

        Assert.Equal(["m", "c", "c", "c", "c", "h", "f"], operations.Operators());
        Assert.Equal("70 40 m", operations[0].ToString());
        Assert.Equal("50 50", $"{operations[1].Number(4)} {operations[1].Number(5)}");
    }

    [Fact]
    public void StrokeStyleOperatorsAreWrittenOnceWhileUnchanged()
    {
        var operations = Draw(canvas =>
        {
            for (var i = 0; i < 2; i++)
            {
                canvas.SetLineWidth(2.5);
                canvas.SetLineCap(PdfLineCap.Round);
                canvas.SetLineJoin(PdfLineJoin.Round);
                canvas.SetMiterLimit(4);
                canvas.SetStrokeColor(new PdfColor(255, 128, 0));
                canvas.MoveTo(0, 0);
                canvas.LineTo(10, 0);
                canvas.Stroke();
            }
        });

        Assert.Equal(["w", "J", "j", "M", "RG", "m", "l", "S", "m", "l", "S"], operations.Operators());
        Assert.Equal("1 0.502 0 RG", operations[4].ToString());
    }

    [Fact]
    public void PageDefaultsAreNotRepeated()
    {
        var operations = Draw(canvas =>
        {
            canvas.SetLineWidth(1);
            canvas.SetLineCap(PdfLineCap.Butt);
            canvas.SetFillColor(PdfColor.Black);
            canvas.SetFillAlpha(1);
            canvas.SetDash([], 0);
        });

        Assert.Empty(operations);
    }

    [Fact]
    public void DashArrayAndPhaseAreWrittenInUserUnits()
    {
        var operations = Draw(canvas =>
        {
            canvas.SetDash([6, 2.5], 1);
            canvas.MoveTo(0, 0);
            canvas.LineTo(100, 0);
            canvas.Stroke();
            canvas.SetDash([], 0);
        });

        Assert.Equal("[6 2.5] 1 d", operations[0].ToString());
        Assert.Equal("[] 0 d", operations[^1].ToString());
    }

    [Fact]
    public void DashesThatAreAllZeroThrow()
    {
        var (_, canvas) = PdfTestDocuments.WithPage();

        Assert.Throws<ArgumentException>(() => canvas.SetDash([0, 0], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => canvas.SetDash([-1, 2], 0));
    }

    [Fact]
    public void RestoringTheStateForgetsWhatWasSetInside()
    {
        var operations = Draw(canvas =>
        {
            canvas.SaveState();
            canvas.SetFillColor(new PdfColor(255, 0, 0));
            canvas.RestoreState();
            canvas.SetFillColor(new PdfColor(255, 0, 0));
        });

        Assert.Equal(["q", "rg", "Q", "rg"], operations.Operators());
    }

    [Fact]
    public void AlphaUsesOneSharedGraphicsStatePerValueAndKind()
    {
        var (document, canvas) = PdfTestDocuments.WithPage();
        canvas.SetFillAlpha(.5);
        canvas.SetFillAlpha(.25);
        canvas.SetFillAlpha(.5);
        canvas.SetStrokeAlpha(.5);

        var file = PdfTestDocuments.SaveAndParse(document);
        var states = file.PageResources(0, "ExtGState");
        var gs = file.PageOperations(0).Where(operation => operation.Operator == "gs").Select(operation => operation.Name(0)).ToList();

        Assert.Equal(3, states.Count);
        Assert.Equal(["GS1", "GS2", "GS1", "GS3"], gs);
        Assert.Equal(.5, Convert.ToDouble(file.Dictionary(states["GS1"])["ca"], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(.5, Convert.ToDouble(file.Dictionary(states["GS3"])["CA"], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("ExtGState", file.Dictionary(states["GS2"]).NameOf("Type"));
    }

    [Fact]
    public void AlphaOutsideZeroToOneThrows()
    {
        var (_, canvas) = PdfTestDocuments.WithPage();

        Assert.Throws<ArgumentOutOfRangeException>(() => canvas.SetFillAlpha(1.5));
        Assert.Throws<ArgumentOutOfRangeException>(() => canvas.SetStrokeAlpha(double.NaN));
    }

    [Fact]
    public void NestedClipsAreBalancedAndEndWithoutPainting()
    {
        var operations = Draw(canvas =>
        {
            canvas.SaveState();
            canvas.AppendRectangle(0, 0, 100, 100);
            canvas.Clip(PdfFillRule.NonZero);
            canvas.SaveState();
            canvas.AppendEllipse(50, 50, 30, 30);
            canvas.Clip(PdfFillRule.EvenOdd);
            canvas.AppendRectangle(0, 0, 100, 100);
            canvas.Fill(PdfFillRule.NonZero);
            canvas.RestoreState();
            canvas.RestoreState();
        });

        var operators = operations.Operators();
        Assert.Equal(["q", "re", "W", "n", "q"], operators.Take(5));
        Assert.Equal(["h", "W*", "n", "re", "f", "Q", "Q"], operators.TakeLast(7));
    }

    [Fact]
    public void TransformWritesTheMatrix()
    {
        var operations = Draw(canvas => canvas.Transform(PdfMatrix.Scaling(.75, .75).Then(PdfMatrix.Translation(28.35, 40))));

        Assert.Equal("0.75 0 0 0.75 28.35 40 cm", operations[0].ToString());
    }

    [Fact]
    public void MatrixThenAppliesTheFirstTransformFirst()
    {
        var matrix = PdfMatrix.Scaling(2, 3).Then(PdfMatrix.Translation(10, 20));

        Assert.Equal((12.0, 23.0), matrix.Apply(1, 1));
        Assert.Equal(PdfMatrix.Identity, PdfMatrix.TopLeftOrigin(50).Then(PdfMatrix.TopLeftOrigin(50)));
    }

    [Fact]
    public void StateChangesInsideAPathThrow()
    {
        var (_, canvas) = PdfTestDocuments.WithPage();
        canvas.MoveTo(0, 0);

        Assert.Throws<InvalidOperationException>(() => canvas.SetLineWidth(2));
        Assert.Throws<InvalidOperationException>(() => canvas.SaveState());
    }

    [Fact]
    public void PaintingWithoutAPathThrows()
    {
        var (_, canvas) = PdfTestDocuments.WithPage();

        Assert.Throws<InvalidOperationException>(() => canvas.Fill(PdfFillRule.NonZero));
        Assert.Throws<InvalidOperationException>(() => canvas.LineTo(1, 1));
        Assert.Throws<InvalidOperationException>(() => canvas.RestoreState());
    }

    [Fact]
    public void NonFiniteCoordinatesThrow()
    {
        var (_, canvas) = PdfTestDocuments.WithPage();

        Assert.Throws<ArgumentOutOfRangeException>(() => canvas.MoveTo(double.NaN, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => canvas.MoveTo(0, double.PositiveInfinity));
    }

    [Fact]
    public void CoordinatesRoundToThreeDecimalsWithoutNegativeZero()
    {
        var operations = Draw(canvas =>
        {
            canvas.MoveTo(-0.0001, 1.23456);
            canvas.LineTo(1e-9, -2.5);
            canvas.Stroke();
        });

        Assert.Equal("0 1.235 m", operations[0].ToString());
        Assert.Equal("0 -2.5 l", operations[1].ToString());
    }

    [Fact]
    public void FormIsAnXObjectStampedWithItsOwnResources()
    {
        var (document, canvas) = PdfTestDocuments.WithPage();
        var form = document.AddForm(20, 10);
        form.Canvas.SetFillAlpha(.5);
        form.Canvas.SetFillColor(PdfColor.Black);
        form.Canvas.AppendEllipse(5, 5, 2, 2);
        form.Canvas.Fill(PdfFillRule.NonZero);
        canvas.DrawForm(form, 100, 200);
        canvas.DrawForm(form, 120, 200);

        var file = PdfTestDocuments.SaveAndParse(document);
        var xobjects = file.PageResources(0, "XObject");
        var stream = file.Stream(xobjects["Fm1"]);
        var formOperations = PdfTestContent.Parse(stream.Decoded);
        var stamps = file.PageOperations(0).Where(operation => operation.Operator == "Do").ToList();

        Assert.Single(xobjects);
        Assert.Equal("Form", stream.Dictionary.NameOf("Subtype"));
        Assert.Equal([0L, 0L, 20L, 10L], (List<object?>)stream.Dictionary["BBox"]!);
        Assert.Equal(2, stamps.Count);
        Assert.Contains("rg", formOperations.Operators());
        Assert.Contains("ExtGState", file.Dictionary(stream.Dictionary["Resources"]).Keys);
    }

    [Fact]
    public void FormCannotDrawItself()
    {
        var document = PdfTestDocuments.Create();
        var form = document.AddForm(10, 10);

        Assert.Throws<InvalidOperationException>(() => form.Canvas.DrawForm(form, 0, 0));
    }

    [Fact]
    public void ResourcesFromAnotherDocumentAreRejected()
    {
        var (_, canvas) = PdfTestDocuments.WithPage();
        var other = PdfTestDocuments.Create();

        Assert.Throws<ArgumentException>(() => canvas.DrawForm(other.AddForm(5, 5), 0, 0));
        Assert.Throws<ArgumentException>(() => canvas.DrawImage(other.AddJpeg(PdfTestJpegs.Rgb(1, 1), false), 0, 0, 1, 1));
    }

    private static IReadOnlyList<PdfTestOperation> Draw(Action<PdfCanvas> draw)
    {
        var (document, canvas) = PdfTestDocuments.WithPage();
        draw(canvas);

        // The first operation is the page's own top-left origin transform.
        return PdfTestDocuments.SaveAndParse(document).PageOperations(0).Skip(1).ToList();
    }
}
