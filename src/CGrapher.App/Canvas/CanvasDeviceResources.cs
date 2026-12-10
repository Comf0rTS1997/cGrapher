using CGrapher.App.Common;
using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

/// <summary>Every Win2D resource the canvas caches, recreated together when the drawing device changes.</summary>
internal sealed class CanvasDeviceResources
{
    // Each object holds at most one geometry and one text entry; twice that many means deleted objects linger.
    private const int EntriesPerObject = 2;
    private const int PruneSlack = 2;

    // Panning across a huge diagram would otherwise keep a resource for every object ever seen; these keep the recently drawn ones.
    private const int GeometryCapacity = 8192;
    private const int TextCapacity = 4096;

    private CanvasDevice device;

    /// <summary>Diagram text families resolve through the app font, so the design family maps to the installed one.</summary>
    public CanvasDeviceResources(AppTextFont textFont)
    {
        ArgumentNullException.ThrowIfNull(textFont);
        // CanvasControl draws on the shared device by default, so measuring can start before the first frame.
        device = CanvasDevice.GetSharedDevice();
        Text = new CanvasTextCache(device, textFont);
        Geometry = new CanvasGeometryCache(device, Strokes, Text);
        Images = new CanvasImageCache(device);
    }

    public CanvasStrokeStyles Strokes { get; } = new();

    public CanvasGeometryCache Geometry { get; }

    public CanvasTextCache Text { get; }

    public CanvasImageCache Images { get; }

    public CanvasDotGrid Grid { get; } = new();

    /// <summary>Switches to the device of the current drawing session, dropping resources of a lost device.</summary>
    public void EnsureDevice(CanvasDevice sessionDevice)
    {
        if (sessionDevice == device)
        {
            return;
        }

        device = sessionDevice;
        Geometry.Reset(sessionDevice);
        Text.Reset(sessionDevice);
        Images.Reset(sessionDevice);
        Grid.Release();
    }

    /// <summary>Another document replaced the current one; image ids may now mean different images.</summary>
    public void ForgetDocument()
    {
        Geometry.Clear();
        Text.Clear();
        Images.Clear();
    }

    /// <summary>The default font changed; wire geometry follows on its own because its key holds the fonts.</summary>
    public void ForgetFonts()
    {
        Text.ForgetFonts();
    }

    /// <summary>Drops cached resources of deleted objects once the caches outgrow the document.</summary>
    public void PruneIfOversized(DiagramDocument document)
    {
        var objects = document.Nodes.Count + document.Wires.Count;
        if (Geometry.Count + Text.Count <= PruneSlack * EntriesPerObject * Math.Max(1, objects))
        {
            return;
        }

        Geometry.Prune(document);
        Text.Prune(document);
    }

    /// <summary>Keeps the caches to the recently drawn objects; cheap when they are within their limits.</summary>
    public void Trim()
    {
        Geometry.Trim(GeometryCapacity);
        Text.Trim(TextCapacity);
    }

    /// <summary>Frees the device resources while the canvas is out of the tree; they are rebuilt on the next draw.</summary>
    public void Release()
    {
        ForgetDocument();
        Grid.Release();
    }
}
