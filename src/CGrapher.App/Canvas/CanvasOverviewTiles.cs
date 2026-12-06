using System.Numerics;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Spatial;
using Microsoft.Graphics.Canvas;
using Microsoft.UI;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>Zoomed-out drawing of wires, shapes and selection outlines as world tiles: recorded when their content changes, rasterized per zoom level, then only blitted.</summary>
internal sealed partial class CanvasOverviewTiles
{
    /// <summary>World size of a tile: a drag re-records little, and a fully zoomed-out frame blits few bitmaps.</summary>
    public const double TileSize = 1024;

    private const int RowShift = 32;

    // Half-octave levels: a bitmap is never shrunk by more than about 1.4 when drawn.
    private const int LevelsPerOctave = 2;

    // Tile bitmaps beyond this many bytes are dropped, least recently drawn first.
    private const long BitmapBudgetBytes = 128L * 1024 * 1024;
    private const double DipsPerInch = 96;

    // Selection outlines reach this far past a node in world units even fully zoomed out (inset plus a screen-wide stroke).
    private const double SelectionMargin = 32;

    private readonly CanvasSceneIndex scene;
    private readonly CanvasDeviceResources resources;
    private readonly Dictionary<long, CanvasOverviewTile> tiles = [];
    private readonly HashSet<string> selected = new(StringComparer.Ordinal);

    // Reused by recording and live drawing, which never nest, so area queries allocate nothing.
    private readonly List<SpatialWireEntry> queriedWires = [];
    private readonly List<DiagramNode> queriedNodes = [];
    private bool everythingChanged = true;
    private SpatialIndex? followed;
    private CanvasColors? colors;
    private CanvasDevice? device;
    private float dpi;
    private long frameNumber;

    public CanvasOverviewTiles(CanvasSceneIndex scene, CanvasDeviceResources resources)
    {
        this.scene = scene;
        this.resources = resources;
    }

    /// <summary>Follows content changes so changed tiles are recorded again; the owner calls it when it starts drawing.</summary>
    public void Attach()
    {
        if (followed is not null)
        {
            throw new InvalidOperationException("The overview already follows content changes.");
        }

        // Changes made while detached were never seen, so every tile is recorded again.
        everythingChanged = true;
        followed = scene.Spatial;
        followed.Changed += OnSpatialChanged;
    }

    /// <summary>Stops following content changes and frees every tile, so an owner that left the tree is not kept alive by the index.</summary>
    public void Detach()
    {
        if (followed is not null)
        {
            followed.Changed -= OnSpatialChanged;
            followed = null;
        }

        Release();
    }

    /// <summary>Blits the tiles in view at whole device pixels, so neighbouring tiles meet without seams, then draws dragged items live over them.</summary>
    public void Draw(CanvasDrawingSession session, CanvasFrame frame)
    {
        TrackDevice(session.Device, frame);
        scene.Spatial.Refresh();
        TrackLiveItems();
        TrackSelection(frame);
        ForgetChangedContent();
        frameNumber++;
        var level = LevelOf(frame.Camera.Zoom);
        var world = session.Transform;
        var antialiasing = session.Antialiasing;
        session.Transform = Matrix3x2.Identity;
        session.Antialiasing = CanvasAntialiasing.Aliased;
        var (left, top) = (Cell(frame.Visible.X), Cell(frame.Visible.Y));
        var (right, bottom) = (Cell(frame.Visible.Right), Cell(frame.Visible.Bottom));
        for (var row = top; row <= bottom; row++)
        {
            for (var column = left; column <= right; column++)
            {
                DrawTile(session, frame, Key(column, row), level);
            }
        }

        session.Antialiasing = antialiasing;
        session.Transform = world;
        DrawLiveItems(session, frame);
        TrimBitmaps();
    }

    /// <summary>Frees every recorded and rasterized tile; the next draw makes them again.</summary>
    public void Release()
    {
        foreach (var tile in tiles.Values)
        {
            tile.Dispose();
        }

        tiles.Clear();
    }

    private static long Key(int column, int row) => ((long)row << RowShift) | (uint)column;

    private static int Cell(double coordinate) => (int)Math.Floor(coordinate / TileSize);

    private static GeoRect TileRect(long key) => new((int)key * TileSize, (int)(key >> RowShift) * TileSize, TileSize, TileSize);

    private static double LevelOf(double zoom) => Math.Pow(2, Math.Ceiling(Math.Log2(zoom) * LevelsPerOctave) / LevelsPerOctave);

    private void DrawTile(CanvasDrawingSession session, CanvasFrame frame, long key, double level)
    {
        if (!tiles.TryGetValue(key, out var tile))
        {
            tile = new CanvasOverviewTile();
            tiles.Add(key, tile);
        }

        if (tile.Content is null && !tile.IsEmpty)
        {
            Record(session.Device, frame, key, tile);
        }

        if (tile.IsEmpty)
        {
            return;
        }

        Rasterize(session.Device, key, tile, level);
        tile.LastDrawn = frameNumber;
        session.DrawImage(tile.Bitmap!, SnappedScreenRect(frame, key), tile.Bitmap!.Bounds);
    }

    // Everything touching the tile is drawn in it in z-order and cut at its edges, so tiles never overlap.
    private void Record(CanvasDevice target, CanvasFrame frame, long key, CanvasOverviewTile tile)
    {
        var rect = TileRect(key);
        scene.WiresIn(rect, queriedWires);
        scene.NodesIn(rect, queriedNodes);
        tile.IsEmpty = !AnyRecordedWire() && !AnyRecordedNode();
        if (tile.IsEmpty)
        {
            return;
        }

        tile.Content = new CanvasCommandList(target);
        using var session = tile.Content.CreateDrawingSession();
        foreach (var entry in queriedWires)
        {
            if (IsRecorded(entry))
            {
                CanvasOverviewPainter.DrawWire(session, entry, rect, frame.Colors, resources);
            }
        }

        foreach (var node in queriedNodes)
        {
            if (IsRecorded(node))
            {
                CanvasOverviewPainter.DrawNode(session, node, scene.ClipOf(node), frame.Colors, resources);
            }
        }

        if (frame.SelectedIds.Count == 0)
        {
            return;
        }

        scene.NodesIn(rect.Inflate(SelectionMargin), queriedNodes);
        foreach (var node in queriedNodes)
        {
            if (IsRecorded(node) && frame.SelectedIds.Contains(node.Id))
            {
                CanvasOverviewPainter.DrawSelection(session, node, frame.Colors, resources.Strokes);
            }
        }
    }

    // Dragged items and their wires are drawn live over the tiles, so tiles leave them out.
    private bool IsRecorded(SpatialWireEntry entry) => !liveWires.Contains(entry.Wire.Id);

    private bool IsRecorded(DiagramNode node) => !node.IsSection && !liveNodes.Contains(node.Id);

    private bool AnyRecordedWire()
    {
        foreach (var entry in queriedWires)
        {
            if (IsRecorded(entry))
            {
                return true;
            }
        }

        return false;
    }

    private bool AnyRecordedNode()
    {
        foreach (var node in queriedNodes)
        {
            if (IsRecorded(node))
            {
                return true;
            }
        }

        return false;
    }

    private void Rasterize(CanvasDevice target, long key, CanvasOverviewTile tile, double level)
    {
        if (tile.IsRasterized && tile.Level == level)
        {
            return;
        }

        var size = (float)(TileSize * level);
        if (tile.Bitmap is not { } bitmap || bitmap.Size.Width != size || bitmap.Dpi != dpi)
        {
            tile.ForgetBitmap();
            bitmap = new CanvasRenderTarget(target, size, size, dpi);
            tile.Bitmap = bitmap;
        }

        var origin = TileRect(key).TopLeft;
        using (var session = bitmap.CreateDrawingSession())
        {
            session.Clear(Colors.Transparent);
            session.Transform = Matrix3x2.CreateTranslation((float)-origin.X, (float)-origin.Y) * Matrix3x2.CreateScale((float)level);
            session.DrawImage(tile.Content);
        }

        tile.Level = level;
        tile.IsRasterized = true;
    }

    // Tile corners rounded to whole device pixels: neighbours share their edges exactly, at most half a pixel off.
    private Rect SnappedScreenRect(CanvasFrame frame, long key)
    {
        var rect = TileRect(key);
        var camera = frame.Camera;
        var pixelsPerDip = dpi / DipsPerInch;
        double Snap(double dip) => Math.Round(dip * pixelsPerDip) / pixelsPerDip;
        var left = Snap((rect.X * camera.Zoom) + camera.Offset.X);
        var top = Snap((rect.Y * camera.Zoom) + camera.Offset.Y);
        var right = Snap((rect.Right * camera.Zoom) + camera.Offset.X);
        var bottom = Snap((rect.Bottom * camera.Zoom) + camera.Offset.Y);
        return new Rect(left, top, right - left, bottom - top);
    }

    private void TrimBitmaps()
    {
        var total = tiles.Values.Sum(tile => tile.BitmapBytes);
        if (total <= BitmapBudgetBytes)
        {
            return;
        }

        foreach (var tile in tiles.Values.Where(tile => tile.Bitmap is not null && tile.LastDrawn < frameNumber).OrderBy(tile => tile.LastDrawn).ToArray())
        {
            if (total <= BitmapBudgetBytes)
            {
                return;
            }

            total -= tile.BitmapBytes;
            tile.ForgetBitmap();
        }
    }
}
