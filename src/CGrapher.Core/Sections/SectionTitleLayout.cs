using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Sections;

/// <summary>Section titles keep a constant on-screen size, so they are laid out in screen space; the box grows and shrinks with the title chip font.</summary>
public static class SectionTitleLayout
{
    public const double Inset = 8;

    /// <summary>Widest title box at the design chip font size.</summary>
    public const double DesignMaxWidth = 280;

    /// <summary>Title box height at the design chip font size.</summary>
    public const double DesignHeight = 24;

    /// <summary>Sections narrower than this on screen hide their title.</summary>
    public const double MinSectionScreenWidth = 72;

    /// <summary>Size of the metrics' title chip relative to the design chip; 1 at the design font size.</summary>
    public static double Scale(DiagramTextMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        return metrics.SectionChip.Height / DiagramTextMetrics.Default.SectionChip.Height;
    }

    /// <summary>Title box height in screen DIPs, which the title chip is centred in.</summary>
    public static double Height(DiagramTextMetrics metrics) => DesignHeight * Scale(metrics);

    /// <summary>Widest title box in screen DIPs, so the same names fit at every chip font size.</summary>
    public static double MaxWidth(DiagramTextMetrics metrics) => DesignMaxWidth * Scale(metrics);

    /// <summary>Screen-space title box, or null when the section is too narrow to show it.</summary>
    public static GeoRect? ScreenBounds(DiagramNode section, CameraState camera, DiagramTextMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(section);
        ArgumentNullException.ThrowIfNull(camera);
        var screenWidth = section.Width * camera.Zoom;
        if (screenWidth < MinSectionScreenWidth)
        {
            return null;
        }

        var origin = camera.WorldToScreen(section.Bounds.TopLeft);
        return new GeoRect(origin.X + Inset, origin.Y + Inset, Math.Min(MaxWidth(metrics), screenWidth - (2 * Inset)), Height(metrics));
    }
}
