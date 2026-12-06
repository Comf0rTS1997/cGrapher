using System.Text.Json.Serialization;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>Background choice; the custom colour is remembered even while another kind is chosen.</summary>
public sealed record ExportBackground
{
    public static PaletteRgb DefaultCustomColor { get; } = ExportColor.White.Rgb;

    public ExportBackgroundKind Kind { get; init; } = ExportBackgroundKind.Canvas;

    /// <summary>Colour used when <see cref="Kind"/> is Custom.</summary>
    [JsonConverter(typeof(ExportRgbJsonConverter))]
    public PaletteRgb CustomColor { get; init; } = DefaultCustomColor;

    public static ExportBackground Of(ExportBackgroundKind kind) => new() { Kind = kind };

    public static ExportBackground Custom(PaletteRgb color) => new() { Kind = ExportBackgroundKind.Custom, CustomColor = color };

    /// <summary>Opaque colour behind the diagram, or null when the background is transparent.</summary>
    public ExportColor? Resolve(ExportSceneColors colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        return Kind switch
        {
            ExportBackgroundKind.Canvas => colors.Background,
            ExportBackgroundKind.White => ExportColor.White,
            ExportBackgroundKind.Custom => ExportColor.FromRgb(CustomColor),
            ExportBackgroundKind.Transparent => null,
            _ => throw new InvalidOperationException($"Unknown background kind '{Kind}'."),
        };
    }

    internal void Validate(ExportFormatInfo format, List<ExportProblem> problems)
    {
        ExportProblems.CheckDefined(problems, Kind, ExportProblemSetting.Background);
        if (Kind == ExportBackgroundKind.Transparent && !format.SupportsTransparency)
        {
            problems.Add(new ExportProblemTransparencyUnsupported(format.Format));
        }
    }
}
