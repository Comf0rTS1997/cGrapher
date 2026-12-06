using System.Numerics;
using System.Runtime.InteropServices.WindowsRuntime;
using CGrapher.Core.Export;
using Microsoft.Graphics.Canvas;
using Windows.Graphics.Imaging;
using Windows.UI;

namespace CGrapher.App.Export;

/// <summary>Renders small export previews for the dialog on a worker thread, keeping decoded images on the shared device until reset.</summary>
public sealed class ExportPreviewRenderer
{
    private const float DipsPerInch = 96;

    // A light checkerboard under transparent previews, as image editors show transparency.
    private const float CheckerSize = 8;
    private static readonly Color checkerLight = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Color checkerDark = Color.FromArgb(0xFF, 0xE6, 0xE6, 0xE6);

    // PDF previews show the whole page, which prints on white paper.
    private static readonly Color paper = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);

    private readonly ExportWin2DRenderer renderer;
    private ExportWin2DBitmaps? bitmaps;
    private bool rendering;
    private bool resetPending;

    public ExportPreviewRenderer(ExportWin2DRenderer renderer)
    {
        this.renderer = renderer;
    }

    /// <summary>Renders the scene, or the PDF page carrying it when a page is given, scaled to fit the area (in DIPs) at the display scale; call on the UI thread, one render at a time.</summary>
    public async Task<SoftwareBitmap> RenderAsync(ExportScene scene, ExportPdfPageLayout? page, ExportPreviewArea area, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (rendering)
        {
            throw new InvalidOperationException("Export previews render one at a time.");
        }

        rendering = true;
        try
        {
            return await RenderWithRecoveryAsync(new PreviewJob(scene, page, area), cancellationToken);
        }
        finally
        {
            rendering = false;
            if (resetPending)
            {
                resetPending = false;
                ReleaseBitmaps();
            }
        }
    }

    /// <summary>Frees the decoded images, for example when the dialog closes; a render in progress frees them when it ends.</summary>
    public void Reset()
    {
        if (rendering)
        {
            resetPending = true;
            return;
        }

        ReleaseBitmaps();
    }

    private static void DrawChecker(CanvasDrawingSession session, int width, int height)
    {
        session.Clear(checkerLight);
        for (var y = 0f; y < height; y += CheckerSize)
        {
            for (var x = ((int)(y / CheckerSize) % 2) * CheckerSize; x < width; x += 2 * CheckerSize)
            {
                session.FillRectangle(x, y, CheckerSize, CheckerSize, checkerDark);
            }
        }
    }

    // A driver update or GPU reset loses the shared device; the images decoded on it go, and one retry draws on its replacement.
    private async Task<SoftwareBitmap> RenderWithRecoveryAsync(PreviewJob job, CancellationToken cancellationToken)
    {
        var images = BitmapsOnSharedDevice();
        try
        {
            return await Task.Run(() => RenderOnWorkerAsync(job, images, cancellationToken), cancellationToken);
        }
        catch (Exception exception) when (images.Device.IsDeviceLost(exception.HResult))
        {
            ReleaseBitmaps();
            var replacement = BitmapsOnSharedDevice();
            return await Task.Run(() => RenderOnWorkerAsync(job, replacement, cancellationToken), cancellationToken);
        }
    }

    // The shared device is fetched for every render, because Win2D replaces it once it is lost.
    private ExportWin2DBitmaps BitmapsOnSharedDevice()
    {
        var device = CanvasDevice.GetSharedDevice();
        if (bitmaps is null || bitmaps.Device != device)
        {
            ReleaseBitmaps();
            bitmaps = new ExportWin2DBitmaps(device);
        }

        return bitmaps;
    }

    private void ReleaseBitmaps()
    {
        bitmaps?.Dispose();
        bitmaps = null;
    }

    private async Task<SoftwareBitmap> RenderOnWorkerAsync(PreviewJob job, ExportWin2DBitmaps images, CancellationToken cancellationToken)
    {
        await images.LoadAsync(job.Scene, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var frame = FrameOf(job);
        var pixels = Draw(job.Scene, images, frame);
        return SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(), BitmapPixelFormat.Bgra8, frame.PixelWidth, frame.PixelHeight, BitmapAlphaMode.Premultiplied);
    }

    // The scene, or the PDF page carrying it, scaled to fit the area at the display scale.
    private static PreviewFrame FrameOf(PreviewJob job)
    {
        var (frameWidth, frameHeight) = job.Page is null ? (job.Scene.Width, job.Scene.Height) : (job.Page.PageWidth, job.Page.PageHeight);
        var pixelsPerUnit = Math.Min(job.Area.Width / frameWidth, job.Area.Height / frameHeight) * job.Area.RasterizationScale;
        var pixelWidth = Math.Max(1, (int)Math.Round(frameWidth * pixelsPerUnit));
        var pixelHeight = Math.Max(1, (int)Math.Round(frameHeight * pixelsPerUnit));
        var toPixels = Matrix3x2.CreateScale((float)pixelsPerUnit);
        if (job.Page is not { } page)
        {
            return new PreviewFrame(pixelWidth, pixelHeight, toPixels, pixelsPerUnit, false);
        }

        var placement = Matrix3x2.CreateScale((float)page.Scale) * Matrix3x2.CreateTranslation((float)page.ContentRect.X, (float)page.ContentRect.Y) * toPixels;
        return new PreviewFrame(pixelWidth, pixelHeight, placement, page.Scale * pixelsPerUnit, true);
    }

    // Dots are kept or skipped at the preview's own scale, so a large grid shrunk below a pixel costs nothing to draw.
    private byte[] Draw(ExportScene scene, ExportWin2DBitmaps loaded, PreviewFrame frame)
    {
        using var target = new CanvasRenderTarget(loaded.Device, frame.PixelWidth, frame.PixelHeight, DipsPerInch);
        using (var session = target.CreateDrawingSession())
        {
            if (frame.OnPaper)
            {
                session.Clear(paper);
            }
            else if (scene.Background is null)
            {
                DrawChecker(session, frame.PixelWidth, frame.PixelHeight);
            }

            session.Transform = frame.Placement;
            renderer.Draw(session, scene, loaded, frame.PixelsPerWorldUnit);
        }

        return target.GetPixelBytes();
    }

    private readonly record struct PreviewJob(ExportScene Scene, ExportPdfPageLayout? Page, ExportPreviewArea Area);

    /// <summary>Pixel size of the preview, the transform from world units to its pixels, pixels per world unit, and whether it shows a PDF page.</summary>
    private readonly record struct PreviewFrame(int PixelWidth, int PixelHeight, Matrix3x2 Placement, double PixelsPerWorldUnit, bool OnPaper);
}
