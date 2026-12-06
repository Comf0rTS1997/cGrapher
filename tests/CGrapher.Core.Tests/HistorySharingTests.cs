using CGrapher.Core.History;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

/// <summary>Undo snapshots share the storage of unchanged content, while equality still compares values.</summary>
public sealed class HistorySharingTests
{
    // More than two chunks, so a change in the middle leaves chunks on both sides untouched.
    private const int ManyNodes = 300;

    [Fact]
    public void ACaptureSharesEveryChunkWithoutAChange()
    {
        var document = Document(Rects(ManyNodes));
        var first = HistoryChunkList<DiagramNode>.Capture(document.Nodes, null);

        var second = HistoryChunkList<DiagramNode>.Capture(document.Nodes, first);

        Assert.Equal(3, second.SharedChunkCount(first));
        Assert.True(second.ContentEquals(first));
    }

    [Fact]
    public void ACaptureCopiesOnlyTheChunkWithTheChangedNode()
    {
        var document = Document(Rects(ManyNodes));
        var first = HistoryChunkList<DiagramNode>.Capture(document.Nodes, null);
        document.ReplaceNode(document.GetNode("n151").WithPosition(-5, -5));

        var second = HistoryChunkList<DiagramNode>.Capture(document.Nodes, first);

        Assert.Equal(2, second.SharedChunkCount(first));
        Assert.False(second.ContentEquals(first));
        Assert.Equal(-5, second[150].X);
        Assert.Equal(150, first[150].X);
    }

    [Fact]
    public void EqualValuesInNewRecordsStillShareAndCompareEqual()
    {
        var document = Document(Rects(ManyNodes));
        var first = HistoryChunkList<DiagramNode>.Capture(document.Nodes, null);
        var unshared = HistoryChunkList<DiagramNode>.Capture(document.Nodes, null);
        document.ReplaceNode(document.GetNode("n7") with { });

        var second = HistoryChunkList<DiagramNode>.Capture(document.Nodes, first);

        Assert.Equal(3, second.SharedChunkCount(first));
        Assert.True(unshared.ContentEquals(first));
        Assert.Equal(0, unshared.SharedChunkCount(first));
    }

    [Fact]
    public void ListsReadBackInOrderAcrossChunkBoundaries()
    {
        var nodes = Rects(ManyNodes);
        var list = HistoryChunkList<DiagramNode>.Capture(nodes, null);

        Assert.Equal(nodes, list);
        Assert.Equal(nodes[^1], list[ManyNodes - 1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => list[ManyNodes]);
        Assert.False(list.ContentEquals(HistoryChunkList<DiagramNode>.Capture(nodes.Take(ManyNodes - 1).ToArray(), list)));
    }

    [Fact]
    public void UndoAfterManyEditsOfALargeDiagramRestoresEveryStep()
    {
        var editor = NewEditor();
        editor.Load(new Serialization.DiagramFileSerializer().Serialize(Document(Rects(ManyNodes))));

        for (var i = 0; i < HistoryStack.Limit; i++)
        {
            var id = $"n{(i % ManyNodes) + 1}";
            editor.SetNodeGeometry(id, editor.Document.GetNode(id).Bounds.Offset(10, 0));
        }

        while (editor.CanUndo)
        {
            editor.Undo();
        }

        Assert.All(editor.Document.Nodes, node => Assert.Equal(int.Parse(node.Id[1..], System.Globalization.CultureInfo.InvariantCulture) - 1, node.X));
        Assert.False(editor.IsDirty);
    }

    private static DiagramNode[] Rects(int count) =>
        Enumerable.Range(0, count).Select(i => Rect($"n{i + 1}", i, 0, 40, 40)).ToArray();
}
