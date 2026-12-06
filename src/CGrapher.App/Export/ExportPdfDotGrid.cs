using CGrapher.Core.Export;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>Draws an export dot grid into a PDF as one form per major cell stamped across the area, like the SVG pattern, so many dots stay small and quick to write.</summary>
internal static class ExportPdfDotGrid
{
    /// <summary>Stamps the grid's tile over its area, clipped to it; dots below a point at the output scale are left out as in the other formats.</summary>
    public static void Draw(PdfDocument document, PdfCanvas canvas, ExportDotGridPrimitive grid)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(grid);
        var hasMinor = grid.MinorCenters().LongCount > 0;
        var hasMajor = grid.MajorCenters().LongCount > 0;
        if (!hasMinor && !hasMajor)
        {
            return;
        }

        var cell = new TileCell(grid.Spacing * grid.DotsPerMajor, Math.Max(grid.MinorRadius, grid.MajorRadius));
        var tile = CreateTile(document, grid, cell, hasMinor, hasMajor);
        canvas.SaveState();
        canvas.AppendRectangle(grid.Area.X, grid.Area.Y, grid.Area.Width, grid.Area.Height);
        canvas.Clip(PdfFillRule.NonZero);
        Stamp(canvas, grid, tile, cell);
        canvas.RestoreState();
    }

    // The tile holds the minor dots of one major cell and the major dot at its corner, with a margin so no dot is cut at the tile edge.
    private static PdfForm CreateTile(PdfDocument document, ExportDotGridPrimitive grid, TileCell cell, bool hasMinor, bool hasMajor)
    {
        var form = document.AddForm(cell.Side, cell.Side);
        var tile = form.Canvas;
        if (hasMinor)
        {
            ExportPdfStyles.SetFill(tile, grid.MinorColor);
            for (var row = 0; row < grid.DotsPerMajor; row++)
            {
                for (var column = 0; column < grid.DotsPerMajor; column++)
                {
                    tile.AppendEllipse(cell.Margin + (column * grid.Spacing), cell.Margin + (row * grid.Spacing), grid.MinorRadius, grid.MinorRadius);
                }
            }

            tile.Fill(PdfFillRule.NonZero);
        }

        if (hasMajor)
        {
            ExportPdfStyles.SetFill(tile, grid.MajorColor);
            tile.AppendEllipse(cell.Margin, cell.Margin, grid.MajorRadius, grid.MajorRadius);
            tile.Fill(PdfFillRule.NonZero);
        }

        return form;
    }

    // Every cell whose dots reach into the area gets a stamp; the clip trims the edges.
    private static void Stamp(PdfCanvas canvas, ExportDotGridPrimitive grid, PdfForm tile, TileCell cell)
    {
        var area = grid.Area;
        var origin = grid.MajorOrigin;
        var firstColumn = Math.Floor((area.X - cell.Margin - origin.X) / cell.Step);
        var lastColumn = Math.Floor((area.Right + cell.Margin - origin.X) / cell.Step);
        var firstRow = Math.Floor((area.Y - cell.Margin - origin.Y) / cell.Step);
        var lastRow = Math.Floor((area.Bottom + cell.Margin - origin.Y) / cell.Step);
        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                canvas.DrawForm(tile, origin.X + (column * cell.Step) - cell.Margin, origin.Y + (row * cell.Step) - cell.Margin);
            }
        }
    }

    /// <summary>Size of one major cell and the margin around it that fits the largest dot.</summary>
    private readonly record struct TileCell(double Step, double Margin)
    {
        public double Side => Step + (2 * Margin);
    }
}
