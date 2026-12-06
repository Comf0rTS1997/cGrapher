namespace CGrapher.Core.Export;

/// <summary>Validation checks for export settings, reported as typed problems.</summary>
internal static class ExportProblems
{
    public static void CheckDefined<T>(List<ExportProblem> problems, T value, ExportProblemSetting setting)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            problems.Add(new ExportProblemUnknownValue(setting, value.ToString()));
        }
    }

    public static void CheckRange(List<ExportProblem> problems, double value, double min, double max, ExportProblemSetting setting, ExportProblemUnit unit)
    {
        if (!double.IsFinite(value) || value < min || value > max)
        {
            problems.Add(new ExportProblemOutOfRange(setting, min, max, value, unit));
        }
    }

    public static void CheckPresent(List<ExportProblem> problems, object? value, ExportProblemSetting setting)
    {
        if (value is null)
        {
            problems.Add(new ExportProblemSettingsMissing(setting));
        }
    }
}
