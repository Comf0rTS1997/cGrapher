using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>One placed line of text: its layout box (advance width by line height) and absolute baseline.</summary>
public readonly record struct ExportTextLine(string Text, GeoRect Box, double Baseline)
{
    /// <summary>Left end of the baseline, where glyph drawing starts.</summary>
    public GeoPoint Origin => new(Box.X, Baseline);

    internal ExportTextLine Offset(double dx, double dy) => new(Text, Box.Offset(dx, dy), Baseline + dy);
}
