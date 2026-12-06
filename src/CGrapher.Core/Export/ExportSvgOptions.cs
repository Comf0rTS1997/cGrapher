namespace CGrapher.Core.Export;

/// <summary>Settings of SVG exports.</summary>
public sealed record ExportSvgOptions
{
    public ExportTextMode TextMode { get; init; } = ExportTextMode.Text;

    /// <summary>Embeds shape images as base64 data; off leaves them out, which keeps the file small.</summary>
    public bool EmbedImages { get; init; } = true;

    /// <summary>Off leaves the background out whatever the common background says, so the SVG is transparent.</summary>
    public bool IncludeBackground { get; init; } = true;

    internal void Validate(List<ExportProblem> problems) => ExportProblems.CheckDefined(problems, TextMode, ExportProblemSetting.SvgTextMode);
}
