using CGrapher.App.Canvas;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.App.Tests;

public sealed class CanvasTextFontTests
{
    private const float DesignShapeLabelSize = 14;
    private const float DesignTextNodeSize = 16;
    private const float DesignChipSize = 12;
    private const float Scale = 2;
    private const float OwnSize = 20;
    private const float OwnWireSize = 22;
    private const float OtherOwnSize = 18;
    private const string OwnFamily = "Consolas";
    private const string OtherOwnFamily = "Georgia";
    private const string OtherDefaultFamily = "Cambria";
    private const double NodeWidth = 160;
    private const double NodeHeight = 80;
    private const double WireLength = 100;

    private static readonly DiagramTextMetrics doubled = new(DiagramTextMetrics.DefaultFontFamily, Scale * DiagramTextMetrics.DefaultFontSize);
    private static readonly DiagramTextMetrics cambria = new(OtherDefaultFamily, DiagramTextMetrics.DefaultFontSize);

    [Fact]
    public void LabelsFollowingTheDefaultTakeTheirRoleSize()
    {
        var shape = Node(DiagramNodeKind.Rectangle, DiagramTextStyle.Plain);
        var text = Node(DiagramNodeKind.Text, DiagramTextStyle.Plain);

        Assert.Equal(new CanvasTextFont(DiagramTextMetrics.DefaultFontFamily, DesignShapeLabelSize, false, false, false), CanvasTextFont.OfNode(shape, DiagramTextMetrics.Default));
        Assert.Equal(DesignTextNodeSize, CanvasTextFont.OfNode(text, DiagramTextMetrics.Default).Size);
        Assert.Equal(Scale * DesignShapeLabelSize, CanvasTextFont.OfNode(shape, doubled).Size);
        Assert.Equal(Scale * DesignTextNodeSize, CanvasTextFont.OfNode(text, doubled).Size);
    }

    [Fact]
    public void OwnFontIsAbsoluteAndKeepsItsStyle()
    {
        var style = new DiagramTextStyle(true, true, true, null) { FontFamily = OwnFamily, FontSize = OwnSize };

        Assert.Equal(new CanvasTextFont(OwnFamily, OwnSize, true, true, true), CanvasTextFont.OfNode(Node(DiagramNodeKind.Rectangle, style), doubled));
    }

    [Fact]
    public void WireLabelsUseTheChipSize()
    {
        Assert.Equal(DesignChipSize, CanvasTextFont.OfWire(Wire(DiagramTextStyle.Plain), DiagramTextMetrics.Default).Size);
        Assert.Equal(Scale * DesignChipSize, CanvasTextFont.OfWire(Wire(DiagramTextStyle.Plain), doubled).Size);
        Assert.Equal(OwnWireSize, CanvasTextFont.OfWire(Wire(DiagramTextStyle.Plain with { FontSize = OwnWireSize }), doubled).Size);
    }

    [Fact]
    public void SectionTitlesAreSemiboldInTheDefaultFamily()
    {
        Assert.Equal(new CanvasTextFont(OtherDefaultFamily, DesignChipSize, true, false, false), CanvasTextFont.OfSectionTitle(cambria));
    }

    [Fact]
    public void ANewDefaultFontChangesTheKeyOfTextFollowingIt()
    {
        var shape = Node(DiagramNodeKind.Rectangle, DiagramTextStyle.Plain);
        var own = Node(DiagramNodeKind.Rectangle, DiagramTextStyle.Plain with { FontFamily = OtherOwnFamily, FontSize = OtherOwnSize });

        Assert.NotEqual(CanvasTextFont.OfNode(shape, DiagramTextMetrics.Default), CanvasTextFont.OfNode(shape, cambria));
        Assert.NotEqual(CanvasTextFont.OfNode(shape, DiagramTextMetrics.Default), CanvasTextFont.OfNode(shape, doubled));
        Assert.Equal(CanvasTextFont.OfNode(own, DiagramTextMetrics.Default), CanvasTextFont.OfNode(own, cambria));
    }

    private static DiagramNode Node(DiagramNodeKind kind, DiagramTextStyle style) => new()
    {
        Id = "n",
        Kind = kind,
        Width = NodeWidth,
        Height = NodeHeight,
        TextStyle = style,
    };

    private static DiagramWire Wire(DiagramTextStyle style) => new()
    {
        Id = "w",
        From = new DiagramWireEnd.Loose(new GeoPoint(0, 0)),
        To = new DiagramWireEnd.Loose(new GeoPoint(WireLength, 0)),
        Label = "label",
        TextStyle = style,
    };
}
