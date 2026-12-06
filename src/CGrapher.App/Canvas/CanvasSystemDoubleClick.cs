using System.Runtime.InteropServices;
using CGrapher.Core.Interaction;

namespace CGrapher.App.Canvas;

/// <summary>Reads the user's double-click time and distance from Windows, so the canvas double clicks like every other app.</summary>
public sealed partial class CanvasSystemDoubleClick
{
    private const string User32 = "user32.dll";
    private const int DoubleClickWidthMetric = 36;
    private const int DoubleClickHeightMetric = 37;

    // Metrics at 96 DPI are in effective pixels, the canvas's screen unit.
    private const uint EffectivePixelDpi = 96;

    /// <summary>Returns the limits as currently set in Windows.</summary>
    public CanvasDoubleClickLimits Current()
    {
        return new CanvasDoubleClickLimits(
            GetDoubleClickTime(),
            GetSystemMetricsForDpi(DoubleClickWidthMetric, EffectivePixelDpi),
            GetSystemMetricsForDpi(DoubleClickHeightMetric, EffectivePixelDpi));
    }

    [LibraryImport(User32)]
    private static partial uint GetDoubleClickTime();

    [LibraryImport(User32)]
    private static partial int GetSystemMetricsForDpi(int index, uint dpi);
}
