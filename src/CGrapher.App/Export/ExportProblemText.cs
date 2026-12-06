using System.Globalization;
using CGrapher.App.Common;
using CGrapher.Core.Export;

namespace CGrapher.App.Export;

/// <summary>Words export problems in the user's language from their kind and details; a problem known only by its text keeps that text.</summary>
public sealed class ExportProblemText
{
    private const string ProblemKeyPrefix = "ExportProblem";
    private const string SettingKeyPrefix = "ExportSetting";
    private const string UnitKeyPrefix = "ExportUnit";
    private const string FormatKeyPrefix = "ExportFormat";
    private const string NumberFormat = "0.###";
    private const string CountFormat = "N0";
    private const string ProblemSeparator = " ";

    private readonly AppStrings strings;

    public ExportProblemText(AppStrings strings)
    {
        this.strings = strings;
    }

    /// <summary>One sentence for the problem; a problem type this app does not know is a bug, so it throws.</summary>
    public string Describe(ExportProblem problem)
    {
        ArgumentNullException.ThrowIfNull(problem);
        var key = ProblemKeyPrefix + problem.Kind;
        return problem switch
        {
            ExportProblemOther other => other.Text,
            ExportProblemUnknownValue unknown => strings.Format(key, Setting(unknown.Setting), unknown.Value),
            ExportProblemOutOfRange range => strings.Format(key, Setting(range.Setting), Number(range.Minimum), Number(range.Maximum), strings.Get(UnitKeyPrefix + range.Unit), Number(range.Value)),
            ExportProblemSettingsMissing missing => strings.Format(key, Setting(missing.Setting)),
            ExportProblemTransparencyUnsupported transparency => strings.Format(key, strings.Get(FormatKeyPrefix + transparency.Format)),
            ExportProblemDotGridOmitted dots => strings.Format(key, Count(dots.DotCount), Count(dots.Limit)),
            ExportProblemEmptyDiagram or ExportProblemNothingSelected => strings.Get(key),
            _ => throw new ArgumentOutOfRangeException(nameof(problem), problem.Kind, $"No wording for export problem {problem.GetType().Name}."),
        };
    }

    /// <summary>The problems as one message, a sentence each.</summary>
    public string Describe(IEnumerable<ExportProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        return string.Join(ProblemSeparator, problems.Select(Describe));
    }

    private static string Number(double value) => value.ToString(NumberFormat, CultureInfo.CurrentCulture);

    private static string Count(long value) => value.ToString(CountFormat, CultureInfo.CurrentCulture);

    private string Setting(ExportProblemSetting setting) => strings.Get(SettingKeyPrefix + setting);
}
