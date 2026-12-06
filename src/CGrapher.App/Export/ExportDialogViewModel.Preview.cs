using System.Diagnostics;
using CGrapher.Core.Export;
using CGrapher.Core.Geometry;
using CGrapher.Core.Palette;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;

namespace CGrapher.App.Export;

public sealed partial class ExportDialogViewModel
{
    private const string PreviewFailedKey = "ExportPreviewFailed";

    private ExportPreviewArea previewArea;
    private CancellationTokenSource? previewCancellation;
    private Task previewLoop = Task.CompletedTask;
    private bool previewRequested;
    private (PreviewSceneKey Key, ExportScene Scene)? cachedScene;
    private PreviewKey? shownPreview;
    private string? previewFailure;

    /// <summary>Gives the size of the preview area in DIPs and the display scale, so the preview renders sharp.</summary>
    public void SetPreviewArea(double width, double height, double rasterizationScale)
    {
        previewArea = new ExportPreviewArea(width, height, rasterizationScale);
        SchedulePreview();
    }

    private static async Task<SoftwareBitmapSource> CreateSourceAsync(SoftwareBitmap bitmap)
    {
        var source = new SoftwareBitmapSource();
        try
        {
            await source.SetBitmapAsync(bitmap);
            return source;
        }
        catch
        {
            source.Dispose();
            throw;
        }
    }

    // A source without a timeout holds nothing to free, and the loop of a closed opening may still read its token.
    private void StartPreviews()
    {
        previewCancellation = new CancellationTokenSource();
    }

    private void StopPreviews()
    {
        previewTimer.Stop();
        previewRequested = false;
        previewCancellation?.Cancel();
        previewCancellation = null;
        cachedScene = null;
        shownPreview = null;
        previewFailure = null;
        PreviewSource = null;
        previewRenderer.Reset();
    }

    private void SchedulePreview()
    {
        previewTimer.Stop();
        previewTimer.Start();
    }

    private void OnPreviewTimerTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        previewRequested = true;
        if (previewLoop.IsCompleted)
        {
            previewLoop = RunPreviewLoopAsync();
        }
    }

    // One render at a time: requests that arrive while one draws collapse into a single render of the latest options.
    private async Task RunPreviewLoopAsync()
    {
        while (previewRequested && previewCancellation is { } cancellation)
        {
            previewRequested = false;
            var token = cancellation.Token;
            try
            {
                await ShowLatestPreviewAsync(token);
                ShowPreviewFailure(null);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // The dialog closed; when it has opened again since, the loop goes on with the new opening's request.
                continue;
            }
            catch (Exception exception)
            {
                // Nothing may escape the loop the timer starts, so a failed preview is traced and shown in the problem bar.
                Trace.TraceError($"The export preview could not be drawn: {exception}");
                shownPreview = null;
                PreviewSource = null;
                ShowPreviewFailure(strings.Format(PreviewFailedKey, exception.Message));
            }
        }
    }

    private async Task ShowLatestPreviewAsync(CancellationToken cancellationToken)
    {
        if (PreviewRequestFor(options) is not { } request)
        {
            shownPreview = null;
            PreviewSource = null;
            return;
        }

        // Settings the preview does not show, such as JPEG quality or the export scale, change nothing on screen.
        if (request.Key == shownPreview)
        {
            return;
        }

        using var bitmap = await previewRenderer.RenderAsync(request.Scene, request.Page, previewArea, cancellationToken);
        var source = await CreateSourceAsync(bitmap);
        if (cancellationToken.IsCancellationRequested)
        {
            // The dialog closed while this was drawn, so nothing shows it.
            source.Dispose();
            return;
        }

        shownPreview = request.Key;
        PreviewSource = source;
    }

    // PDF previews show the page, so page size, orientation, margins and fitting are visible too.
    private PreviewRequest? PreviewRequestFor(ExportOptions current)
    {
        if (previewArea.IsEmpty || current.FindProblems().Any(found => found.Blocks) || ContentAreaOf(current.Common.Scope).Scene is not { } content)
        {
            return null;
        }

        var sceneKey = SceneKeyOf(current, content.AreaWithPadding(current.Common.Padding));
        var scene = SceneFor(sceneKey, current);
        var page = current.Format == ExportFormat.Pdf ? ExportSizing.Pdf(current.Pdf, scene.Width, scene.Height) : null;
        return new PreviewRequest(new PreviewKey(sceneKey, page, previewArea), scene, page);
    }

    // Laying the scene out is the costly part on the UI thread, so it is rebuilt only when a setting that shapes it changes.
    private ExportScene SceneFor(PreviewSceneKey key, ExportOptions current)
    {
        if (cachedScene is { } cached && cached.Key == key)
        {
            return cached.Scene;
        }

        var scene = exports.BuildScene(current);
        cachedScene = (key, scene);
        return scene;
    }

    // Whether an export leaves its dot grid out depends on its output scale, so the scale settings shape the scene only through that.
    private PreviewSceneKey SceneKeyOf(ExportOptions current, GeoRect area) =>
        new(current.Common, current.Format == ExportFormat.Svg && !current.Svg.IncludeBackground, ExportSizing.OmitsDots(current, area.Width, area.Height), exports.AppTheme, exports.ContentRevision);

    // The problem bar shows a failed preview only when nothing more important is wrong.
    private void ShowPreviewFailure(string? message)
    {
        if (message == previewFailure)
        {
            return;
        }

        previewFailure = message;
        Evaluate();
        OnPropertyChanged(nameof(ProblemMessage));
        OnPropertyChanged(nameof(IsProblemOpen));
        OnPropertyChanged(nameof(ProblemSeverity));
    }

    /// <summary>Everything that shapes the scene: the common settings, an SVG without background, a dot grid left out, the app theme and the content.</summary>
    private readonly record struct PreviewSceneKey(ExportCommonOptions Common, bool SvgWithoutBackground, bool DotsOmitted, PaletteTheme AppTheme, int ContentRevision);

    /// <summary>Everything the preview image shows; an equal key means the image on screen is still right.</summary>
    private readonly record struct PreviewKey(PreviewSceneKey Scene, ExportPdfPageLayout? Page, ExportPreviewArea Area);

    private readonly record struct PreviewRequest(PreviewKey Key, ExportScene Scene, ExportPdfPageLayout? Page);
}
