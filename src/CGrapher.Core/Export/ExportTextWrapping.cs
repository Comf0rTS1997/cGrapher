namespace CGrapher.Core.Export;

/// <summary>Line breaking of a text layout request; explicit newlines always start a new line, as in Win2D.</summary>
public enum ExportTextWrapping
{
    /// <summary>Breaks at word boundaries within the maximum width and breaks words that do not fit (Win2D EmergencyBreak).</summary>
    Wrap,

    /// <summary>Never breaks automatically; the maximum width is ignored (Win2D NoWrap).</summary>
    NoWrap,

    /// <summary>Never breaks automatically; a line wider than the maximum width is cut at a character and ends in an ellipsis.</summary>
    NoWrapTrimmed,
}
