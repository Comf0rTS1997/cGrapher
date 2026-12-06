using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;

namespace CGrapher.Bench;

internal sealed partial class BenchSuite
{
    private const int DragSteps = 120;
    private const int DragRepeats = 3;
    private const int MarqueeSteps = 60;
    private const double DragStepPixels = 4;

    // Presses land inside a section title chip, or on a corner handle that sits a few pixels outside its corner.
    private const double TitleChipInsetPixels = 14;
    private const double HandleOffsetPixels = 3;
    private const double SectionMarginPixels = 100;

    private void RunGestures()
    {
        Reload();
        var step = new GeoPoint(DragStepPixels, DragStepPixels * Half);
        var nested = VisibleNode(node => !node.IsSection && node.ParentId is not null);
        Drag("move nested shape", () => Screen(editor.Document.GetNode(nested.Id).Center), step);

        Reload();
        var section = TitledSection();
        Drag("move section + contents", () => Screen(editor.Document.GetNode(section.Id).Bounds.TopLeft) + Inset(TitleChipInsetPixels), step);

        Reload();
        var shape = VisibleNode(node => !node.IsSection);
        editor.Select(shape.Id);
        Drag("resize shape", () => Screen(BottomRight(editor.Document.GetNode(shape.Id))) + Inset(HandleOffsetPixels), step);

        Reload();
        var source = VisibleNode(node => !node.IsSection && node.Kind != DiagramNodeKind.Text);
        Drag("connect drag", () => Screen(ShapePorts.Position(editor.Document.GetNode(source.Id), DiagramPortSide.East)), step);

        Reload();
        Marquee("marquee viewport (per update)", camera.VisibleWorldBounds);
        Marquee("marquee whole diagram (per update)", ContentBounds());
    }

    private static GeoPoint Inset(double pixels) => new(pixels, pixels);

    private static GeoPoint BottomRight(DiagramNode node) => new(node.Bounds.Right, node.Bounds.Bottom);

    // The largest top-level section, brought on screen with its title chip near the top-left; pressing the chip drags it with everything inside.
    private DiagramNode TitledSection()
    {
        var section = editor.Document.Nodes.Where(node => node.IsSection && node.ParentId is null).MaxBy(node => node.Bounds.Area)
            ?? throw new InvalidOperationException("The benchmark diagram has no top-level section.");
        ZoomAt(FullZoom, section.Bounds.TopLeft + new GeoPoint(camera.ViewportWidth * Half, camera.ViewportHeight * Half) - Inset(SectionMarginPixels));
        return section;
    }

    private void Drag(string name, Func<GeoPoint> start, GeoPoint step)
    {
        var moves = Samples(name + " (per pointer move)");
        var releases = Samples(name + " release");
        for (var repeat = 0; repeat < DragRepeats; repeat++)
        {
            var point = start();
            Press(point);
            for (var i = 0; i < DragSteps; i++)
            {
                point += step;
                var next = point;
                moves.Time(() => Move(next));
            }

            var end = point;
            releases.Time(() => Release(end));

            // A wire dropped on empty canvas leaves the shape picker open.
            if (canvas.IsPickerOpen)
            {
                canvas.KeyDown(CanvasKey.Escape, CanvasModifiers.None);
            }
        }

        Add(moves.Result());
        Add(releases.Result());
    }

    private void Marquee(string name, GeoRect target)
    {
        var samples = Samples(name);
        editor.BeginMarquee(false);
        for (var i = 1; i <= MarqueeSteps; i++)
        {
            var fraction = (double)i / MarqueeSteps;
            var rect = target with { Width = target.Width * fraction, Height = target.Height * fraction };
            samples.Time(() => editor.UpdateMarquee(rect));
        }

        editor.EndMarquee();
        Add(samples.Result());
    }
}
