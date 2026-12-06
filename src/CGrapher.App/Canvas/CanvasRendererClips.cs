using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasRenderer
{
    // Section clip layers stay open across consecutive shapes, so each section's clip is pushed once per run of its contents in z-order.
    private readonly List<DiagramNode> openClipSections = [];
    private readonly Stack<CanvasActiveLayer> openClipLayers = new();

    /// <summary>Leaves open only the section layers the shape may draw in, then opens the ones it must be clipped by; the transform must be the world one.</summary>
    private void ClipToSections(CanvasDrawingSession session, CanvasSectionClip clip, GeoRect bounds)
    {
        CloseSectionClips(SharedClipLevels(clip));

        // A shape fully inside its sections draws the same clipped or not, so it opens no layer of its own.
        if (!clip.Clips(bounds))
        {
            return;
        }

        for (var level = openClipSections.Count; level < clip.Count; level++)
        {
            var section = clip[level];
            openClipLayers.Push(session.CreateLayer(OpaqueLayer, resources.Geometry.SectionClip(section)));
            openClipSections.Add(section);
        }
    }

    /// <summary>Closes the innermost open section layers until only the given number remain.</summary>
    private void CloseSectionClips(int keep)
    {
        while (openClipSections.Count > keep)
        {
            openClipLayers.Pop().Dispose();
            openClipSections.RemoveAt(openClipSections.Count - 1);
        }
    }

    private int SharedClipLevels(CanvasSectionClip clip)
    {
        var shared = 0;
        while (shared < openClipSections.Count && shared < clip.Count && ReferenceEquals(openClipSections[shared], clip[shared]))
        {
            shared++;
        }

        return shared;
    }
}
