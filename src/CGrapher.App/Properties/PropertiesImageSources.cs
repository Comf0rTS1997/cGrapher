using CGrapher.Core.Model;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace CGrapher.App.Properties;

/// <summary>Turns stored image bytes into a XAML image source, for x:Bind function bindings.</summary>
public static class PropertiesImageSources
{
    public static ImageSource? FromImage(DiagramImage? image)
    {
        if (image is null)
        {
            return null;
        }

        // The bitmap may decode after this returns, so the in-memory stream is left to the garbage collector.
        var stream = new MemoryStream(image.Data.ToArray(), false);
        var bitmap = new BitmapImage();
        bitmap.SetSource(stream.AsRandomAccessStream());
        return bitmap;
    }
}
