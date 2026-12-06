using CGrapher.App.Canvas;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;

namespace CGrapher.App.Tests;

public sealed class CanvasPointerTimeTests
{
    // The Windows defaults: GetDoubleClickTime and SM_CXDOUBLECLK / SM_CYDOUBLECLK at 96 DPI.
    private const double WindowsDoubleClickMs = 500;
    private const double WindowsDoubleClickBox = 4;

    // An hour after boot, so the timestamps are large like real ones.
    private const ulong AnHourAfterBootMicroseconds = 3_600_000_000;
    private const ulong QuarterSecondMicroseconds = 250_000;
    private const ulong MicrosecondsPerMillisecond = 1000;

    [Fact]
    public void MicrosecondTimestampsBecomeMilliseconds()
    {
        Assert.Equal(1500, CanvasPointerTime.ToMilliseconds(1_500_000));
        Assert.Equal(0.5, CanvasPointerTime.ToMilliseconds(500));
        Assert.Equal(3_600_000, CanvasPointerTime.ToMilliseconds(AnHourAfterBootMicroseconds));
    }

    [Fact]
    public void PointerPressesAQuarterSecondApartDoubleClickWithTheWindowsDefaults()
    {
        var limits = new CanvasDoubleClickLimits(WindowsDoubleClickMs, WindowsDoubleClickBox, WindowsDoubleClickBox);
        var first = PressAt(AnHourAfterBootMicroseconds);
        var tooLate = AnHourAfterBootMicroseconds + ((ulong)WindowsDoubleClickMs * MicrosecondsPerMillisecond) + MicrosecondsPerMillisecond;

        var quick = limits.Judge(first, PressAt(AnHourAfterBootMicroseconds + QuarterSecondMicroseconds));
        var slow = limits.Judge(first, PressAt(tooLate));

        Assert.Equal(CanvasDoubleClickVerdict.Paired, quick.Verdict);
        Assert.Equal(250, quick.IntervalMs);
        Assert.Equal(CanvasDoubleClickVerdict.TooLate, slow.Verdict);
    }

    private static CanvasPointerInput PressAt(ulong timestampMicroseconds) =>
        new(new GeoPoint(100, 100), CanvasModifiers.None, CanvasPointerTime.ToMilliseconds(timestampMicroseconds));
}
