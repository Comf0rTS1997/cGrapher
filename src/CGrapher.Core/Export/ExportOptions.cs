using System.Text.Json.Serialization;

namespace CGrapher.Core.Export;

/// <summary>Everything the export dialog chooses; the app keeps the last-used options per format.</summary>
public sealed record ExportOptions
{
    public ExportFormat Format { get; init; } = ExportFormat.Png;

    public ExportCommonOptions Common { get; init; } = new();

    /// <summary>Used by PNG, JPEG, BMP, TIFF and GIF.</summary>
    public ExportRasterOptions Raster { get; init; } = new();

    public ExportSvgOptions Svg { get; init; } = new();

    public ExportPdfOptions Pdf { get; init; } = new();

    [JsonIgnore]
    public ExportFormatInfo FormatInfo => ExportFormats.Get(Format);

    /// <summary>Defaults for a format: what the canvas shows, except PDF, which prints light on white.</summary>
    public static ExportOptions DefaultFor(ExportFormat format)
    {
        var info = ExportFormats.Get(format);
        if (info.Format != ExportFormat.Pdf)
        {
            return new ExportOptions { Format = format };
        }

        return new ExportOptions
        {
            Format = format,
            Common = new ExportCommonOptions { Theme = ExportTheme.Light, Background = ExportBackground.Of(ExportBackgroundKind.White) },
        };
    }

    /// <summary>Problems with the settings for the chosen format as English sentences; empty when they are valid.</summary>
    public IReadOnlyList<string> Validate() => FindProblems().Select(problem => problem.Message).ToArray();

    /// <summary>Problems with the settings for the chosen format, with kinds and typed details for localised wording; empty when they are valid.</summary>
    public IReadOnlyList<ExportProblem> FindProblems()
    {
        var problems = new List<ExportProblem>();
        ExportProblems.CheckDefined(problems, Format, ExportProblemSetting.Format);
        if (problems.Count > 0)
        {
            return problems;
        }

        ExportProblems.CheckPresent(problems, Common, ExportProblemSetting.CommonSettings);
        ExportProblems.CheckPresent(problems, Raster, ExportProblemSetting.RasterSettings);
        ExportProblems.CheckPresent(problems, Svg, ExportProblemSetting.SvgSettings);
        ExportProblems.CheckPresent(problems, Pdf, ExportProblemSetting.PdfSettings);
        if (problems.Count > 0)
        {
            return problems;
        }

        var info = FormatInfo;
        Common.Validate(info, problems);
        if (info.IsRaster)
        {
            Raster.Validate(info, problems);
        }
        else if (info.Format == ExportFormat.Svg)
        {
            Svg.Validate(problems);
        }
        else
        {
            Pdf.Validate(problems);
        }

        return problems;
    }

    /// <summary>Throws an <see cref="ExportException"/> listing every problem when the settings are not valid.</summary>
    public void EnsureValid()
    {
        var problems = FindProblems();
        if (problems.Count > 0)
        {
            throw new ExportException(problems);
        }
    }

    /// <summary>Opaque colour behind the diagram, or null when the export is transparent.</summary>
    public ExportColor? ResolveBackground(ExportSceneColors colors)
    {
        if (Format == ExportFormat.Svg && !Svg.IncludeBackground)
        {
            return null;
        }

        return Common.Background.Resolve(colors);
    }
}
