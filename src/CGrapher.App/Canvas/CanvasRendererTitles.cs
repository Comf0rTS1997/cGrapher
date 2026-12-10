using System.Numerics;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasRenderer
{
    // The design rings the unselected chip faintly, so it reads as part of its section without competing with it.
    private const float TitleRingWidth = 1;
    private const double TitleRingOpacity = .35;
    private const float Half = (float)CanvasRatios.Half;

    private readonly List<(DiagramNode Section, Rect Chip)> titleChips = [];
    private readonly List<int> deferredTitles = [];

    /// <summary>Section names keep a constant on-screen size, so they are drawn in screen space over everything.</summary>
    private void DrawSectionTitles(CanvasDrawingSession session, CanvasFrame frame)
    {
        titleChips.Clear();
        foreach (var section in frame.Sections)
        {
            if (section.Id == frame.EditingId || SectionTitleLayout.ScreenBounds(section, frame.Camera, frame.TextMetrics) is not { } box || !box.Intersects(frame.Viewport))
            {
                continue;
            }

            titleChips.Add((section, FitTitleChip(section, box, frame.TextMetrics)));
        }

        // Text between chips makes Direct2D flush its batch, so the names no later chip overlaps are drawn after all chips.
        deferredTitles.Clear();
        for (var i = 0; i < titleChips.Count; i++)
        {
            var (section, chip) = titleChips[i];
            DrawTitleChip(session, frame, section, chip);
            if (IsTopmostChip(i))
            {
                deferredTitles.Add(i);
                continue;
            }

            DrawTitleText(session, frame, section, chip);
        }

        foreach (var i in deferredTitles)
        {
            DrawTitleText(session, frame, titleChips[i].Section, titleChips[i].Chip);
        }
    }

    private bool IsTopmostChip(int index)
    {
        var chip = titleChips[index].Chip;
        for (var later = index + 1; later < titleChips.Count; later++)
        {
            var other = titleChips[later].Chip;
            if (other.Left < chip.Right && other.Right > chip.Left && other.Top < chip.Bottom && other.Bottom > chip.Top)
            {
                return false;
            }
        }

        return true;
    }

    // Narrows the title layout to the chip, so names wider than the section end in an ellipsis.
    private Rect FitTitleChip(DiagramNode section, GeoRect box, DiagramTextMetrics metrics)
    {
        var chip = resources.Text.SectionTitle(section, metrics);
        var padding = (float)metrics.SectionChip.PaddingX;
        var height = metrics.SectionChip.Height;
        var width = (float)Math.Min(chip.TextWidth + (2 * padding), box.Width);
        chip.FitWidth(width - (2 * padding));
        return new Rect(box.X, box.Y + ((box.Height - height) * Half), width, height);
    }

    private static void DrawTitleChip(CanvasDrawingSession session, CanvasFrame frame, DiagramNode section, Rect rect)
    {
        var radius = CanvasTextStyles.ChipCornerRadius;
        var colors = frame.Colors;
        var swatch = colors.Swatch(section.Color);
        var selected = frame.SelectedIds.Contains(section.Id);
        session.FillRoundedRectangle(rect, radius, radius, selected ? colors.Accent : CanvasColors.FromRgb(swatch.Fill));
        if (!selected)
        {
            var ring = new Rect(rect.X + Half, rect.Y + Half, rect.Width - TitleRingWidth, rect.Height - TitleRingWidth);
            session.DrawRoundedRectangle(ring, radius - Half, radius - Half, CanvasColors.WithOpacity(CanvasColors.FromRgb(swatch.Stroke), TitleRingOpacity), TitleRingWidth);
        }
    }

    private void DrawTitleText(CanvasDrawingSession session, CanvasFrame frame, DiagramNode section, Rect rect)
    {
        var chipMetrics = frame.TextMetrics.SectionChip;
        var chip = resources.Text.SectionTitle(section, frame.TextMetrics);
        var colors = frame.Colors;
        var selected = frame.SelectedIds.Contains(section.Id);
        var stroke = CanvasColors.FromRgb(colors.Swatch(section.Color).Stroke);
        var origin = new Vector2((float)(rect.X + chipMetrics.PaddingX), (float)(rect.Y + ((chipMetrics.Height - chip.TextHeight) * Half)));
        session.DrawTextLayout(chip.Layout, origin, selected ? colors.TextOnAccent : stroke);
    }
}
