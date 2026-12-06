using CGrapher.Core.Editing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Svg;
using Microsoft.UI;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace CGrapher.App.Common;

/// <summary>Renders SVG files to PNG with Win2D at the editor's maximum image size.</summary>
public sealed class ImageImportSvgRasterizer
{
    private const string ViewBoxAttribute = "viewBox";
    private const string WidthAttribute = "width";
    private const string HeightAttribute = "height";
    private const float FullViewportPercent = 100;
    private const float RenderDpi = 96;
    private const string NotSupportedKey = "ImageImportSvgNotSupported";
    private const string UnreadableKey = "ImageImportSvgUnreadable";
    private const string NoSizeKey = "ImageImportSvgNoSize";

    private readonly AppStrings strings;

    public ImageImportSvgRasterizer(AppStrings strings)
    {
        this.strings = strings;
    }

    public async Task<ImageImportData> ImportAsync(IRandomAccessStream source, string fileName)
    {
        var device = CanvasDevice.GetSharedDevice();
        if (!CanvasSvgDocument.IsSupported(device))
        {
            throw new NotSupportedException(strings.Get(NotSupportedKey));
        }

        using var document = await LoadAsync(device, source);
        var viewBox = NormalizeViewport(document.Root);
        var (width, height) = ImageImportSizing.Scale(viewBox.Width, viewBox.Height, DiagramEditor.ImageMaxPixels);
        using var target = new CanvasRenderTarget(device, width, height, RenderDpi);
        using (var session = target.CreateDrawingSession())
        {
            session.Clear(Colors.Transparent);
            session.DrawSvg(document, new Size(width, height));
        }

        using var output = new InMemoryRandomAccessStream();
        await target.SaveAsync(output, CanvasBitmapFileFormat.Png);
        var data = await ImageImportRasterCodec.ReadAllBytesAsync(output);
        return new ImageImportData(data, ImageImportRasterCodec.PngMimeType, width, height, fileName);
    }

    private static double AbsoluteLength(CanvasSvgNamedElement root, string attribute)
    {
        if (!root.IsAttributeSpecified(attribute))
        {
            return 0;
        }

        var value = root.GetLengthAttribute(attribute, out var units);
        return units == CanvasSvgLengthUnits.Number ? value : 0;
    }

    private static bool IsUsable(double length) => double.IsFinite(length) && length > 0;

    private async Task<CanvasSvgDocument> LoadAsync(CanvasDevice device, IRandomAccessStream source)
    {
        try
        {
            return await CanvasSvgDocument.LoadAsync(device, source);
        }
        catch (ArgumentException exception)
        {
            // Direct2D reports malformed markup as an invalid argument.
            throw new InvalidDataException(strings.Get(UnreadableKey), exception);
        }
    }

    // Gives the root a view box and a 100% size so the drawing scales to whatever viewport it is rendered into.
    private Rect NormalizeViewport(CanvasSvgNamedElement root)
    {
        var viewBox = root.IsAttributeSpecified(ViewBoxAttribute)
            ? root.GetRectangleAttribute(ViewBoxAttribute)
            : new Rect(0, 0, AbsoluteLength(root, WidthAttribute), AbsoluteLength(root, HeightAttribute));
        if (!IsUsable(viewBox.Width) || !IsUsable(viewBox.Height))
        {
            throw new InvalidDataException(strings.Get(NoSizeKey));
        }

        root.SetRectangleAttribute(ViewBoxAttribute, viewBox);
        root.SetLengthAttribute(WidthAttribute, FullViewportPercent, CanvasSvgLengthUnits.Percentage);
        root.SetLengthAttribute(HeightAttribute, FullViewportPercent, CanvasSvgLengthUnits.Percentage);
        return viewBox;
    }
}
