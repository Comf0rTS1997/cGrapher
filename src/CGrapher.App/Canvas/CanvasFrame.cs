using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;

namespace CGrapher.App.Canvas;

/// <summary>Everything one redraw of the canvas depends on besides the document.</summary>
internal sealed class CanvasFrame
{
    // Strokes, halos and handles reach a little past an item's bounds, partly in world and partly in screen units.
    private const double CullMarginWorld = 8;
    private const double CullMarginPixels = 16;

    public CanvasFrame(
        CameraState camera,
        CanvasOverlay? overlay,
        CanvasColors colors,
        IReadOnlyList<DiagramNode> sections,
        IReadOnlySet<string> selectedIds,
        bool showDots,
        float dpi,
        DiagramTextMetrics textMetrics)
    {
        Camera = camera;
        Overlay = overlay;
        Colors = colors;
        Sections = sections;
        SelectedIds = selectedIds;
        ShowDots = showDots;
        Dpi = dpi;
        TextMetrics = textMetrics;
        Visible = camera.VisibleWorldBounds.Inflate(CullMarginWorld + (CullMarginPixels / camera.Zoom));
        Viewport = new GeoRect(0, 0, camera.ViewportWidth, camera.ViewportHeight);
    }

    public CameraState Camera { get; }

    /// <summary>Interaction overlay, or null before the canvas is attached.</summary>
    public CanvasOverlay? Overlay { get; }

    public CanvasColors Colors { get; }

    /// <summary>Sections in draw order (outermost first).</summary>
    public IReadOnlyList<DiagramNode> Sections { get; }

    public IReadOnlySet<string> SelectedIds { get; }

    public bool ShowDots { get; }

    public float Dpi { get; }

    /// <summary>Default fonts and chip sizes every label is drawn with unless it has a font of its own.</summary>
    public DiagramTextMetrics TextMetrics { get; }

    /// <summary>World area worth drawing; items outside it are culled.</summary>
    public GeoRect Visible { get; }

    /// <summary>Screen area of the canvas in DIPs.</summary>
    public GeoRect Viewport { get; }

    /// <summary>Object whose label is open in the in-place editor and therefore not drawn.</summary>
    public string? EditingId => Overlay?.EditingObjectId;

    /// <summary>Wire whose end is being dragged; it is drawn faded.</summary>
    public string? GhostWireId => Overlay?.GhostWireId;

    /// <summary>Wire under the idle pointer; it gets the faint hover halo.</summary>
    public string? HoverWireId => Overlay?.HoverWireId;
}
