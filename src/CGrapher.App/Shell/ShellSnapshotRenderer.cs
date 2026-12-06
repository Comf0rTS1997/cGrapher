using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace CGrapher.App.Shell;

/// <summary>Renders the window content plus its open dialogs and menus, which live in popups RenderTargetBitmap skips.</summary>
internal static class ShellSnapshotRenderer
{
    private const int BytesPerPixel = 4;
    private const int AlphaOffset = 3;
    private const int OpaqueAlpha = 255;

    /// <summary>Returns BGRA8 premultiplied pixels of the root with every open popup composited on top.</summary>
    public static async Task<ShellSnapshotImage> RenderAsync(FrameworkElement root, int width, int height)
    {
        var image = await CaptureAsync(root, width, height);
        foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot))
        {
            if (popup.Child is not FrameworkElement child || child.ActualWidth <= 0 || child.ActualHeight <= 0)
            {
                continue;
            }

            var origin = child.TransformToVisual(root).TransformPoint(default);
            var layer = await CaptureAsync(child, (int)Math.Round(child.ActualWidth), (int)Math.Round(child.ActualHeight));
            Blend(image, layer, (int)Math.Round(origin.X), (int)Math.Round(origin.Y));
        }

        return image;
    }

    private static async Task<ShellSnapshotImage> CaptureAsync(UIElement element, int width, int height)
    {
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(element, width, height);
        var pixels = await bitmap.GetPixelsAsync();
        return new ShellSnapshotImage(pixels.ToArray(), bitmap.PixelWidth, bitmap.PixelHeight);
    }

    private static void Blend(ShellSnapshotImage target, ShellSnapshotImage layer, int left, int top)
    {
        for (var y = 0; y < layer.Height; y++)
        {
            var targetY = top + y;
            if (targetY < 0 || targetY >= target.Height)
            {
                continue;
            }

            for (var x = 0; x < layer.Width; x++)
            {
                var targetX = left + x;
                if (targetX < 0 || targetX >= target.Width)
                {
                    continue;
                }

                BlendPixel(target.Pixels, ((targetY * target.Width) + targetX) * BytesPerPixel, layer.Pixels, ((y * layer.Width) + x) * BytesPerPixel);
            }
        }
    }

    // Source-over for premultiplied colour: result = source + target * (1 - source alpha).
    private static void BlendPixel(byte[] target, int targetIndex, byte[] source, int sourceIndex)
    {
        var inverseAlpha = OpaqueAlpha - source[sourceIndex + AlphaOffset];
        for (var channel = 0; channel < BytesPerPixel; channel++)
        {
            target[targetIndex + channel] = (byte)(source[sourceIndex + channel] + (target[targetIndex + channel] * inverseAlpha / OpaqueAlpha));
        }
    }
}
