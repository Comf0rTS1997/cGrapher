using CGrapher.Core.Geometry;
using CGrapher.Core.Sections;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class SectionsClipPathTests
{
    // A section the reviewer hovered: rounding put its inner corner box inside out.
    private const double TinyOrigin = 248.6685841570928;
    private const double TinySize = 2.213805145902468;

    [Fact]
    public void TopLevelNodeIsNotClipped()
    {
        var document = Document([Rect("n1", 0, 0, 100, 50)]);

        var clip = SectionClipPath.Of(document, document.GetNode("n1"));

        Assert.Same(SectionClipPath.None, clip);
        Assert.True(clip.IsNone);
        Assert.Null(clip.Bounds);
        Assert.True(clip.Contains(new GeoPoint(-1000, 1000)));
    }

    [Fact]
    public void NestedNodeIsClippedByEveryAncestorOutermostFirst()
    {
        var document = Document(
        [
            Section("outer", 0, 0, 400, 300),
            Section("inner", 200, 100, 300, 100) with { ParentId = "outer" },
            Rect("n1", 250, 120, 100, 50) with { ParentId = "inner" },
        ]);

        var clip = SectionClipPath.Of(document, document.GetNode("n1"));

        Assert.Equal([new GeoRect(0, 0, 400, 300), new GeoRect(200, 100, 300, 100)], clip.Rects);
        AssertRect(200, 100, 200, 100, clip.Bounds!.Value);
        Assert.Equal(2, clip.Outlines().Count);
    }

    [Fact]
    public void ContainmentFollowsTheRoundedCornersOfEveryRectangle()
    {
        var document = Document(
        [
            Section("outer", 0, 0, 400, 300),
            Section("inner", 200, 100, 300, 100) with { ParentId = "outer" },
            Rect("n1", 250, 120, 100, 50) with { ParentId = "inner" },
        ]);
        var clip = SectionClipPath.Of(document, document.GetNode("n1"));

        Assert.True(clip.Contains(new GeoPoint(300, 150)));
        Assert.True(clip.Contains(new GeoPoint(200, 150)));
        Assert.False(clip.Contains(new GeoPoint(450, 150)));
        Assert.False(clip.Contains(new GeoPoint(201, 101)));
        Assert.True(clip.Contains(new GeoPoint(210, 110)));
        Assert.True(clip.Contains(new GeoRect(220, 120, 100, 50)));
        Assert.False(clip.Contains(new GeoRect(350, 120, 100, 50)));
    }

    [Fact]
    public void OutlineIsARoundedRectangleWithTheSectionRadius()
    {
        var outline = SectionClipPath.Outline(new GeoRect(10, 20, 100, 60));

        Assert.Equal("M20 20L100 20A10 10 0 0 1 110 30L110 70A10 10 0 0 1 100 80L20 80A10 10 0 0 1 10 70L10 30A10 10 0 0 1 20 20Z", outline.ToSvgData());
    }

    [Fact]
    public void SectionsSmallerThanTwoCornerRadiiClipWithoutThrowing()
    {
        var document = Document([Section("s1", TinyOrigin, TinyOrigin, TinySize, TinySize), Rect("n1", TinyOrigin, TinyOrigin, 1, 1) with { ParentId = "s1" }]);
        var clip = SectionClipPath.Of(document, document.GetNode("n1"));
        var center = new GeoRect(TinyOrigin, TinyOrigin, TinySize, TinySize).Center;

        Assert.True(clip.Contains(center));
        Assert.True(clip.Contains(new GeoPoint(TinyOrigin, center.Y)));
        Assert.False(clip.Contains(new GeoPoint(TinyOrigin, TinyOrigin)));
        Assert.False(clip.Contains(new GeoRect(TinyOrigin, TinyOrigin, TinySize, TinySize)));
    }

    [Theory]
    [InlineData(.1, 50)]
    [InlineData(19.999999999999996, 20.000000000000004)]
    [InlineData(1e-300, 1e-300)]
    [InlineData(123456.78901234567, .30000000000000004)]
    public void ContainmentNeverThrowsForAnySectionSize(double width, double height)
    {
        var rect = new GeoRect(TinyOrigin, -TinyOrigin, width, height);
        var document = Document([Section("s1", rect.X, rect.Y, width, height), Rect("n1", rect.X, rect.Y, 1, 1) with { ParentId = "s1" }]);
        var clip = SectionClipPath.Of(document, document.GetNode("n1"));

        Assert.True(clip.Contains(rect.Center));
        Assert.False(clip.Contains(new GeoPoint(rect.Right + 1, rect.Bottom)));
    }

    [Fact]
    public void ClipRectanglesCannotBeChangedThroughTheList()
    {
        var document = Document([Section("s1", 0, 0, 200, 100), Rect("n1", 10, 10, 50, 50) with { ParentId = "s1" }]);
        var clip = SectionClipPath.Of(document, document.GetNode("n1"));

        Assert.False(clip.Rects is GeoRect[] or List<GeoRect>);
        Assert.False(clip.Offset(1, 1).Rects is GeoRect[] or List<GeoRect>);
    }

    [Fact]
    public void OffsetMovesEveryRectangle()
    {
        var document = Document([Section("s1", 0, 0, 200, 100), Rect("n1", 10, 10, 50, 50) with { ParentId = "s1" }]);

        var clip = SectionClipPath.Of(document, document.GetNode("n1")).Offset(5, -5);

        Assert.Equal([new GeoRect(5, -5, 200, 100)], clip.Rects);
        Assert.Same(SectionClipPath.None, SectionClipPath.None.Offset(5, 5));
    }
}
