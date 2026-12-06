using System.Text.Json.Serialization;

namespace CGrapher.Core.Export;

/// <summary>Settings of PNG, JPEG, BMP, TIFF and GIF exports.</summary>
public sealed record ExportRasterOptions
{
    public const double MinScale = .25;

    public const double MaxScale = 8;

    public const double DefaultScale = 2;

    public const int MinDpi = 36;

    public const int MaxDpi = 1200;

    public const int DefaultDpi = 150;

    public const int MinJpegQuality = 1;

    public const int MaxJpegQuality = 100;

    public const int DefaultJpegQuality = 90;

    /// <summary>Scale factors the dialog offers as presets (1× to 4×).</summary>
    public static IReadOnlyList<double> ScalePresets { get; } = [1, 2, 3, 4];

    /// <summary>Resolutions the dialog offers as presets.</summary>
    public static IReadOnlyList<int> DpiPresets { get; } = [72, 96, 150, 300];

    public ExportRasterSizing Sizing { get; init; } = ExportRasterSizing.Scale;

    /// <summary>Output pixels per world unit when sizing by scale.</summary>
    public double Scale { get; init; } = DefaultScale;

    /// <summary>Print resolution when sizing by DPI; 96 DPI is 1×.</summary>
    public int Dpi { get; init; } = DefaultDpi;

    /// <summary>JPEG quality from 1 to 100; other formats ignore it.</summary>
    public int JpegQuality { get; init; } = DefaultJpegQuality;

    /// <summary>Output pixels per world unit for the chosen sizing.</summary>
    [JsonIgnore]
    public double EffectiveScale => Sizing == ExportRasterSizing.Dpi ? Dpi / ExportUnits.DipsPerInch : Scale;

    /// <summary>Resolution to write into the file; scaled exports get 96 × scale so they keep their size in documents.</summary>
    [JsonIgnore]
    public double EffectiveDpi => Sizing == ExportRasterSizing.Dpi ? Dpi : Scale * ExportUnits.DipsPerInch;

    internal void Validate(ExportFormatInfo format, List<ExportProblem> problems)
    {
        ExportProblems.CheckDefined(problems, Sizing, ExportProblemSetting.RasterSizing);
        if (Sizing == ExportRasterSizing.Scale)
        {
            ExportProblems.CheckRange(problems, Scale, MinScale, MaxScale, ExportProblemSetting.Scale, ExportProblemUnit.Times);
        }
        else
        {
            ExportProblems.CheckRange(problems, Dpi, MinDpi, MaxDpi, ExportProblemSetting.Resolution, ExportProblemUnit.Dpi);
        }

        if (format.HasQuality)
        {
            ExportProblems.CheckRange(problems, JpegQuality, MinJpegQuality, MaxJpegQuality, ExportProblemSetting.JpegQuality, ExportProblemUnit.Percent);
        }
    }
}
