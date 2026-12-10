using System.Numerics;
using CGrapher.Core.Camera;
using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

/// <summary>Draws the document and the interaction overlay in the design's layer order.</summary>
internal sealed partial class CanvasRenderer
{
    private readonly CanvasSceneIndex scene;
    private readonly CanvasDeviceResources resources;
    private readonly CanvasOverviewTiles overview;

    public CanvasRenderer(CanvasSceneIndex scene, CanvasDeviceResources resources)
    {
        this.scene = scene;
        this.resources = resources;
        overview = new CanvasOverviewTiles(scene, resources);
    }

    /// <summary>Background, dot grid, sections, wires, shapes and overlay in world space, then section titles in screen space; zoomed far out, wires and shapes come from the overview.</summary>
    public void Draw(CanvasDrawingSession session, CanvasFrame frame)
    {
        resources.EnsureDevice(session.Device);
        session.Clear(frame.Colors.Background);
        if (frame.ShowDots)
        {
            resources.Grid.Draw(session, frame.Camera, frame.Colors, frame.Dpi);
        }

        var world = WorldTransform(frame.Camera);
        session.Transform = world;
        DrawSections(session, frame);
        var isOverview = CanvasLevelOfDetail.IsOverview(frame.Camera.Zoom, frame.TextMetrics);
        if (isOverview)
        {
            overview.Draw(session, frame);
            DrawOverviewWireHalos(session, frame);
        }
        else
        {
            DrawWires(session, frame);
            DrawShapes(session, frame, world);
        }

        if (frame.Overlay is { } overlay)
        {
            DrawOverlay(session, frame, overlay, world, isOverview);
        }

        session.Transform = Matrix3x2.Identity;
        DrawSectionTitles(session, frame);
        resources.Trim();
    }

    /// <summary>Follows content changes for the overview; call when the canvas starts drawing.</summary>
    public void Attach() => overview.Attach();

    /// <summary>Stops following content changes and frees the recorded overview, while the canvas is out of the tree.</summary>
    public void Detach() => overview.Detach();

    /// <summary>World to screen: scale by the zoom, then translate by the camera offset.</summary>
    public static Matrix3x2 WorldTransform(CameraState camera) =>
        Matrix3x2.CreateScale((float)camera.Zoom) * Matrix3x2.CreateTranslation((float)camera.Offset.X, (float)camera.Offset.Y);
}
