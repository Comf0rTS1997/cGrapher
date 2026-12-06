using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using Windows.Storage;

namespace CGrapher.App.Canvas;

/// <summary>Adds an image file dropped on the canvas: onto a shape it replaces the shape's image, elsewhere it becomes a new image node.</summary>
public sealed class CanvasImageDrop
{
    // The drop point is exact, so shapes are hit without the pointer's tolerance.
    private const double DropHitTolerance = 0;

    private readonly DiagramEditor editor;
    private readonly ImageImportService imageImport;

    public CanvasImageDrop(DiagramEditor editor, ImageImportService imageImport)
    {
        this.editor = editor;
        this.imageImport = imageImport;
    }

    /// <summary>Returns the first file the importer accepts, or null when the drag carries none.</summary>
    public static IStorageFile? FirstImageFile(IReadOnlyList<IStorageItem> items) =>
        items.OfType<IStorageFile>().FirstOrDefault(file => ImageImportService.IsSupportedFile(file.Name));

    /// <summary>Imports the file at the world point; returns the message to show when it failed, or null.</summary>
    public async Task<string?> DropAsync(IStorageFile file, GeoPoint world)
    {
        var result = await imageImport.ImportAsync(file);
        if (result.Status == ImageImportStatus.Failed)
        {
            return result.Error ?? throw new InvalidOperationException("A failed import has no message.");
        }

        if (result.Image is not { } image)
        {
            return null;
        }

        var imageId = editor.AddImage(image.Data.Span, image.MimeType);
        if (editor.HitTester.NodeAt(world, DropHitTolerance) is { IsSection: false } target)
        {
            editor.SetNodeImage(target.Id, imageId);
            return null;
        }

        editor.AddImageNode(world, imageId, image.PixelWidth, image.PixelHeight, Path.GetFileNameWithoutExtension(image.FileName));
        return null;
    }
}
