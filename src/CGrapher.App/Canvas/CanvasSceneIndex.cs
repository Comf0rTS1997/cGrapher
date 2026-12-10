using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;
using CGrapher.Core.Spatial;

namespace CGrapher.App.Canvas;

/// <summary>Document queries the canvas and minimap need every frame, cached until the content changes.</summary>
internal sealed class CanvasSceneIndex(DiagramEditor editor)
{
    private static readonly IReadOnlySet<string> noSelection = new HashSet<string>(StringComparer.Ordinal);

    // Every child of a section shares its clip, so clips are cached per parent rather than per shape.
    private readonly Dictionary<string, CanvasSectionClip> clipsByParent = new(StringComparer.Ordinal);
    private IReadOnlyList<DiagramNode>? sectionsByDepth;
    private GeoRect? contentBounds;
    private bool boundsKnown;
    private int selectionVisibilityChanges;

    public DiagramDocument Document => editor.Document;

    /// <summary>Advances with every content change, so caches drawn from the content know when they are stale.</summary>
    public int Revision { get; private set; }

    /// <summary>Node and wire bounds by area; its change notifications say which world areas to redraw.</summary>
    public SpatialIndex Spatial => editor.Spatial;

    /// <summary>Advances whenever the drawn selection changes, including when it is hidden or shown again.</summary>
    public int SelectionRevision => editor.SelectionRevision + selectionVisibilityChanges;

    /// <summary>Selection to draw: the editor's, or none while it is hidden.</summary>
    public IReadOnlySet<string> SelectedIds => HidesSelection ? noSelection : editor.SelectedIds;

    /// <summary>Hides the selection highlight without changing the selection, as the read-only canvas does.</summary>
    public bool HidesSelection
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            selectionVisibilityChanges++;
        }
    }

    /// <summary>Nodes being dragged; they are clipped only by the sections they carry along.</summary>
    public IReadOnlySet<string> MovingIds => editor.MovingIds;

    /// <summary>Sections outermost first, which is their draw order.</summary>
    public IReadOnlyList<DiagramNode> SectionsByDepth => sectionsByDepth ??= editor.Sections.SectionsByDepth();

    /// <summary>Bounds of all nodes and wire routes, or null for an empty document.</summary>
    public GeoRect? ContentBounds
    {
        get
        {
            if (!boundsKnown)
            {
                contentBounds = editor.ContentBounds;
                boundsKnown = true;
            }

            return contentBounds;
        }
    }

    /// <summary>Nodes, sections included, drawn in the area, in z-order.</summary>
    public IReadOnlyList<DiagramNode> NodesIn(GeoRect area) => editor.Spatial.NodesIntersecting(area);

    /// <summary>Fills the list with the nodes, sections included, drawn in the area, in z-order; per-frame callers reuse one list and allocate nothing.</summary>
    public void NodesIn(GeoRect area, List<DiagramNode> results) => editor.Spatial.NodesIntersecting(area, results);

    /// <summary>Routed wires drawn in the area, in z-order.</summary>
    public IReadOnlyList<SpatialWireEntry> WiresIn(GeoRect area) => editor.Spatial.WiresIntersecting(area);

    /// <summary>Fills the list with the routed wires drawn in the area, in z-order; per-frame callers reuse one list and allocate nothing.</summary>
    public void WiresIn(GeoRect area, List<SpatialWireEntry> results) => editor.Spatial.WiresIntersecting(area, results);

    /// <summary>Sections the shape is clipped to; while dragged, it is only clipped by sections it carries along.</summary>
    public CanvasSectionClip ClipOf(DiagramNode node)
    {
        if (node.ParentId is not { } parentId)
        {
            return CanvasSectionClip.None;
        }

        var clip = ClipOfParent(parentId, node);
        var moving = editor.MovingIds;
        return moving.Count > 0 && moving.Contains(node.Id) ? clip with { Skip = LiftedLevels(node, moving) } : clip;
    }

    public void Invalidate()
    {
        Revision++;
        sectionsByDepth = null;
        boundsKnown = false;
        clipsByParent.Clear();
    }

    // The sections around the dragged root stay behind until the drop decides where it belongs.
    private int LiftedLevels(DiagramNode node, IReadOnlySet<string> moving)
    {
        var root = node;
        while (root.ParentId is { } parentId && moving.Contains(parentId) && Document.FindNode(parentId) is { } parent)
        {
            root = parent;
        }

        return root.ParentId is { } rootParentId ? ClipOfParent(rootParentId, root).Sections.Count : 0;
    }

    private CanvasSectionClip ClipOfParent(string parentId, DiagramNode child)
    {
        if (!clipsByParent.TryGetValue(parentId, out var clip))
        {
            clip = new CanvasSectionClip(AncestorSections(child), SectionClipPath.Of(Document, child), 0);
            clipsByParent[parentId] = clip;
        }

        return clip;
    }

    // The same ancestor walk SectionClipPath makes, keeping the sections themselves for their cached clip geometry.
    private DiagramNode[] AncestorSections(DiagramNode node)
    {
        var sections = new List<DiagramNode>();
        var parentId = node.ParentId;
        for (var depth = 0; parentId is not null && depth < SectionHierarchy.MaxDepth; depth++)
        {
            if (Document.FindNode(parentId) is not { } parent)
            {
                break;
            }

            if (parent.IsSection)
            {
                sections.Add(parent);
            }

            parentId = parent.ParentId;
        }

        sections.Reverse();
        return [.. sections];
    }
}
