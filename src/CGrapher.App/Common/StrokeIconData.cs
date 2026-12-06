namespace CGrapher.App.Common;

/// <summary>Path data for one 20x20 view-box icon, kept as strings because WinUI geometries cannot be shared between elements.</summary>
public sealed class StrokeIconData
{
    private const double OpaqueFill = 1.0;

    /// <summary>Gets or sets the path data stroked solid.</summary>
    public string? Stroke { get; set; }

    /// <summary>Gets or sets the path data stroked with <see cref="DashPattern"/>.</summary>
    public string? DashedStroke { get; set; }

    /// <summary>Gets or sets the dash and gap lengths in view-box units, SVG style (for example "2 2").</summary>
    public string? DashPattern { get; set; }

    /// <summary>Gets or sets the path data filled with the foreground.</summary>
    public string? Fill { get; set; }

    /// <summary>Gets or sets the opacity applied to the <see cref="Fill"/> layer.</summary>
    public double FillOpacity { get; set; } = OpaqueFill;
}
