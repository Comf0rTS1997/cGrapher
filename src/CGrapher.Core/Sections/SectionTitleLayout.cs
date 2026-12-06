using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Sections;

/// <summary>Section titles keep a constant on-screen size, so they are laid out in screen space.</summary>
public static class SectionTitleLayout
{
    public const double Inset = 8;

    public const double MaxWidth = 280;

    public const double Height = 24;

    /// <summary>Sections narrower than this on screen hide their title.</summary>
    public const double MinSectionScreenWidth = 72;

    /// <summary>Screen-space title box, or null when the section is too narrow to show it.</summary>
    public static GeoRect? ScreenBounds(DiagramNode section, CameraState camera)
    {
        ArgumentNullException.ThrowIfNull(section);
        ArgumentNullException.ThrowIfNull(camera);
        var screenWidth = section.Width * camera.Zoom;
        if (screenWidth < MinSectionScreenWidth)
        {
            return null;
        }

        var origin = camera.WorldToScreen(section.Bounds.TopLeft);
        return new GeoRect(origin.X + Inset, origin.Y + Inset, Math.Min(MaxWidth, screenWidth - (2 * Inset)), Height);
    }
}
