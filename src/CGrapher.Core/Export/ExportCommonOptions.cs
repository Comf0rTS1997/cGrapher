using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>Settings every format shares.</summary>
public sealed record ExportCommonOptions
{
    public const double MinPadding = 0;

    public const double MaxPadding = 512;

    public const double DefaultPadding = 24;

    public ExportScope Scope { get; init; } = ExportScope.WholeDiagram;

    public ExportTheme Theme { get; init; } = ExportTheme.FollowApp;

    /// <summary>Space around the content in world units (pixels at 1×); it scales with the output like the diagram.</summary>
    public double Padding { get; init; } = DefaultPadding;

    public ExportBackground Background { get; init; } = new();

    /// <summary>Draws the canvas dot grid behind the diagram.</summary>
    public bool IncludeDots { get; init; }

    /// <summary>Palette theme the export is drawn in, given the app's effective theme.</summary>
    public PaletteTheme ResolveTheme(PaletteTheme appTheme) => Theme switch
    {
        ExportTheme.Light => PaletteTheme.Light,
        ExportTheme.Dark => PaletteTheme.Dark,
        ExportTheme.FollowApp => appTheme,
        _ => throw new InvalidOperationException($"Unknown export theme '{Theme}'."),
    };

    internal void Validate(ExportFormatInfo format, List<ExportProblem> problems)
    {
        ExportProblems.CheckDefined(problems, Scope, ExportProblemSetting.Scope);
        ExportProblems.CheckDefined(problems, Theme, ExportProblemSetting.Theme);
        ExportProblems.CheckRange(problems, Padding, MinPadding, MaxPadding, ExportProblemSetting.Padding, ExportProblemUnit.Pixels);
        ExportProblems.CheckPresent(problems, Background, ExportProblemSetting.BackgroundSettings);
        Background?.Validate(format, problems);
    }
}
