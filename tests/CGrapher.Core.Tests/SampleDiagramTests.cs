using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Sections;
using CGrapher.Core.Serialization;

namespace CGrapher.Core.Tests;

public sealed class SampleDiagramTests
{
    private static readonly string orderPipelinePath = Path.Combine(AppContext.BaseDirectory, "Samples", "order-pipeline.cgraph");

    [Fact]
    public void OrderPipelineSampleLoadsWithItsSectionsShapesAndWires()
    {
        var document = new DiagramFileSerializer().Deserialize(File.ReadAllText(orderPipelinePath));

        Assert.Equal(11, document.Nodes.Count);
        Assert.Equal(["Bootstrap", "Handling"], document.Nodes.Where(node => node.IsSection).Select(node => node.Label));
        Assert.Equal(8, document.Wires.Count);
        Assert.All(document.Wires, wire => Assert.Equal(DiagramRouting.Elbow, wire.Routing));
        Assert.All(document.Wires, wire => Assert.NotNull(wire.From.AttachedNodeId));
        Assert.All(document.Wires, wire => Assert.NotNull(wire.To.AttachedNodeId));
        Assert.Equal("Order pipeline · draft", document.GetNode("n3").Label);
        Assert.True(document.GetNode("n3").TextStyle.Bold);
    }

    [Fact]
    public void OrderPipelineParentsMatchTheSectionGeometry()
    {
        var document = new DiagramFileSerializer().Deserialize(File.ReadAllText(orderPipelinePath));
        var parents = document.Nodes.ToDictionary(node => node.Id, node => node.ParentId);

        new SectionHierarchy(document).ReparentAll();

        Assert.Equal(["n4", "n5", "n6"], ChildrenOf(document, "n1"));
        Assert.Equal(["n9", "n10"], ChildrenOf(document, "n2"));
        Assert.Equal(parents, document.Nodes.ToDictionary(node => node.Id, node => node.ParentId));
    }

    [Fact]
    public void OrderPipelineWiresCarryTheDemoStyling()
    {
        var document = new DiagramFileSerializer().Deserialize(File.ReadAllText(orderPipelinePath));

        var warmUp = document.GetWire("w13");
        var no = document.GetWire("w16");
        var readWrite = document.GetWire("w18");

        Assert.True(warmUp.Dashed);
        Assert.Equal("warm-up", warmUp.Label);
        Assert.Equal(DiagramColor.FromKey(PaletteKey.Red), no.Color);
        Assert.Equal(DiagramColor.FromKey(PaletteKey.Red), no.TextStyle.TextColor);
        Assert.True(no.TextStyle.Bold);
        Assert.True(readWrite.ArrowStart);
        Assert.Equal(new DiagramWireEnd.Attached("n9", DiagramPortSide.East), readWrite.From);
        Assert.Equal(DiagramColor.FromKey(PaletteKey.Yellow), document.GetNode("n2").Color);
    }

    private static string[] ChildrenOf(DiagramDocument document, string sectionId) =>
        document.Nodes.Where(node => node.ParentId == sectionId).Select(node => node.Id).ToArray();
}
