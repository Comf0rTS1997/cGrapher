using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

/// <summary>One world tile of the overview: its drawing recorded once per content change, and rasterized once per zoom level.</summary>
internal sealed class CanvasOverviewTile : IDisposable
{
    /// <summary>Wires, shapes and selection outlines touching the tile, in world space; null until recorded.</summary>
    public CanvasCommandList? Content { get; set; }

    /// <summary>True when the tile was recorded and nothing touches it.</summary>
    public bool IsEmpty { get; set; }

    /// <summary>The content rasterized at <see cref="Level"/>; stale once <see cref="IsRasterized"/> is false.</summary>
    public CanvasRenderTarget? Bitmap { get; set; }

    public double Level { get; set; }

    public bool IsRasterized { get; set; }

    /// <summary>Frame number of the last draw, for dropping the bitmaps of tiles long out of view.</summary>
    public long LastDrawn { get; set; }

    /// <summary>Bytes the bitmap holds on the GPU.</summary>
    public long BitmapBytes => Bitmap is { } bitmap ? (long)bitmap.SizeInPixels.Width * bitmap.SizeInPixels.Height * sizeof(int) : 0;

    /// <summary>The content changed: record and rasterize it again on its next draw.</summary>
    public void ForgetContent()
    {
        Content?.Dispose();
        Content = null;
        IsEmpty = false;
        IsRasterized = false;
    }

    public void ForgetBitmap()
    {
        Bitmap?.Dispose();
        Bitmap = null;
        IsRasterized = false;
    }

    public void Dispose()
    {
        ForgetContent();
        ForgetBitmap();
    }
}
