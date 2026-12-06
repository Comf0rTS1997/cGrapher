using System.Globalization;

namespace CGrapher.Core.Export;

/// <summary>One export problem with typed details for localised wording; Message is the English text for logs and tests.</summary>
public abstract record ExportProblem
{
    private protected ExportProblem()
    {
    }

    public abstract ExportProblemKind Kind { get; }

    public abstract string Message { get; }

    /// <summary>True when the export cannot go ahead; false for a warning the export works around.</summary>
    public virtual bool Blocks => true;

    private protected static string NameOf(ExportProblemSetting setting) => setting switch
    {
        ExportProblemSetting.Format => "export format",
        ExportProblemSetting.Scope => "export scope",
        ExportProblemSetting.Theme => "theme",
        ExportProblemSetting.Padding => "Padding",
        ExportProblemSetting.Background => "background",
        ExportProblemSetting.BackgroundSettings => "background settings",
        ExportProblemSetting.CommonSettings => "common export settings",
        ExportProblemSetting.RasterSettings => "image settings",
        ExportProblemSetting.SvgSettings => "SVG settings",
        ExportProblemSetting.PdfSettings => "PDF settings",
        ExportProblemSetting.RasterSizing => "raster sizing",
        ExportProblemSetting.Scale => "Scale",
        ExportProblemSetting.Resolution => "Resolution",
        ExportProblemSetting.JpegQuality => "JPEG quality",
        ExportProblemSetting.SvgTextMode or ExportProblemSetting.PdfTextMode => "text mode",
        ExportProblemSetting.PdfPageSize => "page size",
        ExportProblemSetting.PdfOrientation => "page orientation",
        ExportProblemSetting.PdfMargins => "Margins",
        _ => throw new ArgumentOutOfRangeException(nameof(setting), setting, "Unknown export setting."),
    };

    private protected static string SymbolOf(ExportProblemUnit unit) => unit switch
    {
        ExportProblemUnit.Pixels => "px",
        ExportProblemUnit.Times => "×",
        ExportProblemUnit.Dpi => "DPI",
        ExportProblemUnit.Percent => "%",
        ExportProblemUnit.Millimetres => "mm",
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown unit."),
    };
}

/// <summary>A problem known only by its English message, such as unreadable saved settings.</summary>
public sealed record ExportProblemOther(string Text) : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.Other;

    public override string Message => Text;
}

/// <summary>An enum setting holds a value the enum does not define.</summary>
public sealed record ExportProblemUnknownValue(ExportProblemSetting Setting, string Value) : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.UnknownValue;

    public override string Message => $"Unknown {NameOf(Setting)} '{Value}'.";
}

/// <summary>A numeric setting lies outside its allowed range.</summary>
public sealed record ExportProblemOutOfRange(ExportProblemSetting Setting, double Minimum, double Maximum, double Value, ExportProblemUnit Unit) : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.OutOfRange;

    public override string Message =>
        string.Create(CultureInfo.InvariantCulture, $"{NameOf(Setting)} must be between {Minimum} and {Maximum} {SymbolOf(Unit)}; it is {Value}.");
}

/// <summary>A group of settings is missing altogether.</summary>
public sealed record ExportProblemSettingsMissing(ExportProblemSetting Setting) : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.SettingsMissing;

    public override string Message => $"The {NameOf(Setting)} are missing.";
}

/// <summary>A transparent background was chosen for a format that cannot store transparency.</summary>
public sealed record ExportProblemTransparencyUnsupported(ExportFormat Format) : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.TransparencyUnsupported;

    public override string Message =>
        $"{ExportFormats.Get(Format).DisplayName} files cannot have a transparent background; choose the canvas colour, white or a custom colour.";
}

/// <summary>Warning: drawing the dot grid would take more than Limit dots, so the export leaves it out.</summary>
public sealed record ExportProblemDotGridOmitted(long DotCount, long Limit) : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.DotGridOmitted;

    public override string Message =>
        string.Create(CultureInfo.InvariantCulture, $"The dot grid would need up to {DotCount} dots, more than the {Limit} an export draws, so it is left out.");

    public override bool Blocks => false;
}

/// <summary>The whole diagram was to be exported, but it has nothing in it.</summary>
public sealed record ExportProblemEmptyDiagram : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.EmptyDiagram;

    public override string Message => "The diagram is empty, so there is nothing to export.";
}

/// <summary>The selection was to be exported, but nothing is selected.</summary>
public sealed record ExportProblemNothingSelected : ExportProblem
{
    public override ExportProblemKind Kind => ExportProblemKind.NothingSelected;

    public override string Message => "Nothing is selected; select what to export or export the whole diagram.";
}
