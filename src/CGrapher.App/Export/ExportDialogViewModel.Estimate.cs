using System.Globalization;
using CGrapher.Core.Export;
using CGrapher.Core.Geometry;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Export;

public sealed partial class ExportDialogViewModel
{
    private const string EstimateRasterKey = "ExportEstimateRaster";
    private const string EstimatePixelsKey = "ExportEstimatePixels";
    private const string EstimatePageKey = "ExportEstimatePage";
    private const string EstimateFittedPageKey = "ExportEstimateFittedPage";
    private const string PageNameKeyPrefix = "ExportPageName";
    private const string LandscapeKey = "ExportOrientationWordLandscape";
    private const string PortraitKey = "ExportOrientationWordPortrait";
    private const string TooLargeKey = "ExportTooLarge";
    private const string ClippedKey = "ExportClipped";
    private const string WholeNumberFormat = "0";
    private const string MillimetreFormat = "0.#";

    // Problems come first, then the estimate, so the bar always explains a disabled Export button.
    private void Evaluate()
    {
        problem = null;
        estimateText = string.Empty;
        var found = options.FindProblems();
        if (found.Any(item => item.Blocks))
        {
            problem = new DialogProblem(problemText.Describe(found.Where(item => item.Blocks)), InfoBarSeverity.Warning, true);
            return;
        }

        var content = ContentAreaOf(options.Common.Scope);
        if (content.Scene is not { } scene)
        {
            problem = new DialogProblem(content.Error ?? string.Empty, InfoBarSeverity.Warning, true);
            return;
        }

        var area = scene.AreaWithPadding(options.Common.Padding);
        estimateText = Describe(area.Width, area.Height);
        problem = TooLarge(area.Width, area.Height) ?? Notice(found, area);
    }

    // Only the scope moves the content, so each scope's bounds are laid out once per opening and padding is applied to them.
    private ContentArea ContentAreaOf(ExportScope scope)
    {
        if (contentAreas.TryGetValue(scope, out var known))
        {
            return known;
        }

        ContentArea area;
        try
        {
            var probe = ExportOptions.DefaultFor(ExportFormat.Svg) with { Common = new ExportCommonOptions { Scope = scope } };
            area = new ContentArea(exports.BuildScene(probe), null);
        }
        catch (ExportException exception)
        {
            area = new ContentArea(null, problemText.Describe(exception.Details));
        }

        contentAreas[scope] = area;
        return area;
    }

    private string Describe(double width, double height)
    {
        var culture = CultureInfo.CurrentCulture;
        if (options.FormatInfo.IsRaster)
        {
            var size = ExportSizing.Raster(options.Raster, width, height);
            return strings.Format(EstimateRasterKey, size.PixelWidth, size.PixelHeight, Math.Round(size.Dpi).ToString(WholeNumberFormat, culture));
        }

        if (options.Format == ExportFormat.Svg)
        {
            return strings.Format(EstimatePixelsKey, width.ToString(WholeNumberFormat, culture), height.ToString(WholeNumberFormat, culture));
        }

        var page = ExportSizing.Pdf(options.Pdf, width, height);
        var widthMm = ExportUnits.PointsToMillimetres(page.PageWidth).ToString(MillimetreFormat, culture);
        var heightMm = ExportUnits.PointsToMillimetres(page.PageHeight).ToString(MillimetreFormat, culture);
        if (options.Pdf.PageSize == ExportPdfPageSize.FitToDiagram)
        {
            return strings.Format(EstimateFittedPageKey, widthMm, heightMm);
        }

        var orientation = strings.Get(page.IsLandscape ? LandscapeKey : PortraitKey);
        return strings.Format(EstimatePageKey, strings.Get(PageNameKeyPrefix + options.Pdf.PageSize), orientation, widthMm, heightMm);
    }

    private DialogProblem? TooLarge(double width, double height)
    {
        if (!options.FormatInfo.IsRaster)
        {
            return null;
        }

        var size = ExportSizing.Raster(options.Raster, width, height);
        return size.IsTooLarge ? new DialogProblem(strings.Format(TooLargeKey, size.PixelWidth, size.PixelHeight), InfoBarSeverity.Warning, true) : null;
    }

    // Without a blocking problem, a failed export comes first, then what the export works around, such as a clipped page or a dot grid left out, then a failed preview.
    private DialogProblem? Notice(IReadOnlyList<ExportProblem> found, GeoRect area)
    {
        if (failure is not null)
        {
            return new DialogProblem(failure, InfoBarSeverity.Error, false);
        }

        var notes = new List<string>();
        if (options.Format == ExportFormat.Pdf && ExportSizing.Pdf(options.Pdf, area.Width, area.Height).IsClipped)
        {
            notes.Add(strings.Get(ClippedKey));
        }

        var warnings = found.Concat(ExportSizing.FindWarnings(options, area.Width, area.Height)).ToArray();
        if (warnings.Length > 0)
        {
            notes.Add(problemText.Describe(warnings));
        }

        if (notes.Count > 0)
        {
            return new DialogProblem(string.Join(ProblemSeparator, notes), InfoBarSeverity.Informational, false);
        }

        return previewFailure is null ? null : new DialogProblem(previewFailure, InfoBarSeverity.Warning, false);
    }
}
