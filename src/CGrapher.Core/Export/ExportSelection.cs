using CGrapher.Core.Model;
using CGrapher.Core.Sections;

namespace CGrapher.Core.Export;

/// <summary>Picks the objects an export scope covers.</summary>
internal static class ExportSelection
{
    /// <summary>Whole diagram, or the selected nodes with their section contents plus the wires whose attached ends all stay inside (selected wires always).</summary>
    public static ExportSceneContent Resolve(DiagramDocument document, ExportScope scope, IReadOnlySet<string> selectedIds)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selectedIds);
        var hierarchy = new SectionHierarchy(document);
        if (scope == ExportScope.WholeDiagram)
        {
            if (document.Nodes.Count == 0 && document.Wires.Count == 0)
            {
                throw new ExportException(new ExportProblemEmptyDiagram());
            }

            return Content(document, hierarchy, _ => true, document.Wires);
        }

        var selectedNodes = document.Nodes.Where(node => selectedIds.Contains(node.Id));
        var nodeIds = hierarchy.WithDescendants(selectedNodes).Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var wires = document.Wires.Where(wire => selectedIds.Contains(wire.Id) || EndsInside(wire, nodeIds)).ToArray();
        if (nodeIds.Count == 0 && wires.Length == 0)
        {
            throw new ExportException(new ExportProblemNothingSelected());
        }

        return Content(document, hierarchy, nodeIds.Contains, wires);
    }

    private static ExportSceneContent Content(DiagramDocument document, SectionHierarchy hierarchy, Func<string, bool> includes, IReadOnlyList<DiagramWire> wires) => new(
        hierarchy.SectionsByDepth().Where(section => includes(section.Id)).ToArray(),
        document.Nodes.Where(node => !node.IsSection && includes(node.Id)).ToArray(),
        wires);

    // A wire belongs to the selection when at least one end is attached and every attached end is inside; loose ends come along.
    private static bool EndsInside(DiagramWire wire, IReadOnlySet<string> nodeIds)
    {
        var from = wire.From.AttachedNodeId;
        var to = wire.To.AttachedNodeId;
        if (from is null && to is null)
        {
            return false;
        }

        return (from is null || nodeIds.Contains(from)) && (to is null || nodeIds.Contains(to));
    }
}
