using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace CGrapher.App.Canvas;

/// <summary>Flyout-depth shadow for the floating canvas surfaces.</summary>
internal static class CanvasSurfaceChrome
{
    // Flyouts sit at this depth in the Fluent elevation ramp.
    private const float FlyoutElevation = 32;

    /// <summary>Lifts the surface and casts its shadow onto the receiver, which must not be one of its ancestors.</summary>
    public static void CastShadow(UIElement surface, UIElement receiver)
    {
        var shadow = new ThemeShadow();
        shadow.Receivers.Add(receiver);
        surface.Shadow = shadow;
        surface.Translation = new Vector3(0, 0, FlyoutElevation);
    }
}
