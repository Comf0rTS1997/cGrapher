namespace CGrapher.Core.Export;

/// <summary>What an export problem is about, so the app can word it in the user's language.</summary>
public enum ExportProblemKind
{
    /// <summary>A problem known only by its English message.</summary>
    Other,
    UnknownValue,
    OutOfRange,
    SettingsMissing,
    TransparencyUnsupported,
    DotGridOmitted,
    EmptyDiagram,
    NothingSelected,
}
