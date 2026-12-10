using CGrapher.App.Shell;
using CGrapher.Core.Editing;
using CGrapher.Core.Export;
using CGrapher.Core.Palette;
using Microsoft.UI.Xaml;

namespace CGrapher.App.Export;

/// <summary>Builds export scenes of the open diagram and writes them to files in every export format.</summary>
public sealed class ExportService
{
    private readonly DiagramEditor editor;
    private readonly ShellThemeService theme;
    private readonly ExportSceneBuilder sceneBuilder;
    private readonly ExportRasterWriter rasterWriter;
    private readonly ExportSvgWriter svgWriter;
    private readonly ExportPdfWriter pdfWriter;
    private readonly ExportActivity activity;

    public ExportService(
        DiagramEditor editor,
        ShellThemeService theme,
        ExportSceneBuilder sceneBuilder,
        ExportRasterWriter rasterWriter,
        ExportSvgWriter svgWriter,
        ExportPdfWriter pdfWriter,
        ExportActivity activity)
    {
        this.editor = editor;
        this.theme = theme;
        this.sceneBuilder = sceneBuilder;
        this.rasterWriter = rasterWriter;
        this.svgWriter = svgWriter;
        this.pdfWriter = pdfWriter;
        this.activity = activity;
        editor.Changed += OnEditorChanged;
    }

    /// <summary>Gets the palette theme the Follow app choice draws in.</summary>
    public PaletteTheme AppTheme => theme.ActualTheme == ElementTheme.Dark ? PaletteTheme.Dark : PaletteTheme.Light;

    /// <summary>Gets whether anything is selected, which the Selection scope needs.</summary>
    public bool HasSelection => editor.SelectedIds.Count > 0;

    /// <summary>Gets a number that advances whenever the content or selection changes, so cached scenes know when they are stale.</summary>
    public int ContentRevision { get; private set; }

    /// <summary>Lays the open diagram out for the options; call on the UI thread, which owns the document; throws ExportException when there is nothing to export.</summary>
    public ExportScene BuildScene(ExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return sceneBuilder.Build(new ExportSceneRequest(editor.Document, editor.SelectedIds, options, AppTheme, editor.Settings.TextMetrics));
    }

    /// <summary>Writes the scene to the path through a temporary file beside it, so a failed or cancelled export never leaves a partial file; drawing and encoding run off the UI thread.</summary>
    public Task WriteAsync(ExportScene scene, ExportOptions options, string documentName, string path)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentName);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        options.EnsureValid();

        // Read on the UI thread, which owns the settings, before the writers move off it.
        var defaultFamily = editor.Settings.TextMetrics.DefaultFamily;
        return activity.RunAsync(cancellationToken => ExportTempFile.WriteAsync(
            path,
            (stream, token) => WriteToAsync(scene, options, documentName, defaultFamily, stream, token),
            cancellationToken));
    }

    private Task WriteToAsync(ExportScene scene, ExportOptions options, string documentName, string defaultFamily, Stream stream, CancellationToken cancellationToken)
    {
        if (options.FormatInfo.IsRaster)
        {
            return rasterWriter.WriteAsync(scene, options, stream, cancellationToken);
        }

        if (options.Format == ExportFormat.Svg)
        {
            return Task.Run(() => svgWriter.Write(scene, options.Svg, stream), cancellationToken);
        }

        var title = options.Pdf.ResolveTitle(documentName);
        return Task.Run(() => pdfWriter.WriteAsync(scene, options.Pdf, title, defaultFamily, stream, cancellationToken), cancellationToken);
    }

    private void OnEditorChanged(object? sender, DiagramEditorChangedEventArgs args)
    {
        if (args.ContentChanged || args.DocumentReplaced || args.SelectionChanged)
        {
            ContentRevision++;
        }
    }
}
