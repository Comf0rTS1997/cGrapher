using CGrapher.Core.Export;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using Role = CGrapher.Core.Export.ExportPrimitiveRole;
using static CGrapher.Core.Tests.Export.ExportTestScenes;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Export;

public sealed class ExportSceneBuilderTests
{
    private const int Precision = 6;
    private const string Mono = "Cascadia Mono";

    // A section the reviewer hovered: smaller than two corner radii.
    private const double TinyOrigin = 248.6685841570928;
    private const double TinySize = 2.213805145902468;
    private const double ClipRounding = 1e-9;

    private static readonly ExportPrimitiveRole[] sampleRoles =
    [
        Role.Background,
        Role.Section, Role.Section,
        Role.Wire, Role.WireArrowHead,
        Role.Wire, Role.WireArrowHead, Role.WireLabelChip, Role.WireLabel,
        Role.Wire, Role.WireArrowHead,
        Role.Wire, Role.WireArrowHead, Role.WireLabelChip, Role.WireLabel,
        Role.Wire, Role.WireArrowHead, Role.WireLabelChip, Role.WireLabel,
        Role.Wire, Role.WireArrowHead,
        Role.Wire, Role.WireArrowHead, Role.WireArrowHead, Role.WireLabelChip, Role.WireLabel,
        Role.Wire, Role.WireArrowHead,
        Role.ShapeLabel,
        Role.Shape, Role.ShapeLabel,
        Role.Shape, Role.ShapeLabel,
        Role.Shape, Role.ShapeLabel,
        Role.Shape, Role.ShapeLabel,
        Role.Shape, Role.ShapeLabel,
        Role.Shape, Role.ShapeLabel,
        Role.Shape, Role.CylinderRim, Role.ShapeLabel,
        Role.Shape, Role.ShapeLabel,
        Role.SectionTitleChip, Role.SectionTitleRing, Role.SectionTitle,
        Role.SectionTitleChip, Role.SectionTitleRing, Role.SectionTitle,
    ];

    [Fact]
    public void SampleFollowsTheCanvasLayerOrder()
    {
        var scene = Build(Sample(), LightOptions(ExportFormat.Png));

        Assert.Equal(sampleRoles, scene.Primitives.Select(primitive => primitive.Role));
        Assert.Equal(["w12", "w13", "w14", "w15", "w16", "w17", "w18", "w19"], SourcesOf(scene, Role.Wire));
        Assert.Equal(["n3", "n4", "n5", "n6", "n7", "n8", "n9", "n10", "n11"], SourcesOf(scene, Role.ShapeLabel));
        Assert.Equal(["n1", "n2"], SourcesOf(scene, Role.SectionTitle));
    }

    [Fact]
    public void PrimitivesUseExportCoordinatesInsideThePaddedArea()
    {
        var document = Sample();
        var scene = Build(document, LightOptions(ExportFormat.Png));

        var background = Assert.IsType<ExportRectPrimitive>(scene.Primitives[0]);
        AssertRect(0, 0, scene.Width, scene.Height, background.Rect);
        Assert.Equal(Math.Floor(scene.ContentBounds.X - ExportCommonOptions.DefaultPadding), scene.Area.X);
        Assert.Equal(Math.Ceiling(scene.ContentBounds.Bottom + ExportCommonOptions.DefaultPadding), scene.Area.Bottom);
        // Text nodes have no outline, so only their ink counts.
        Assert.All(document.Nodes.Where(node => node.Kind != DiagramNodeKind.Text), node => Assert.True(scene.ContentBounds.Contains(node.Bounds)));
        Assert.All(scene.Primitives.Skip(1), primitive => Assert.True(new GeoRect(0, 0, scene.Width, scene.Height).Contains(primitive.Bounds)));
        var section = Assert.IsType<ExportRectPrimitive>(scene.Primitives[1]);
        Assert.Equal(document.GetNode("n1").Bounds, World(scene, section.Rect));
    }

    [Fact]
    public void BoundsIncludeWireLabelChipsBeyondTheNodes()
    {
        var document = Document([Rect("n1", 0, 0, 40, 40), Rect("n2", 200, 0, 40, 40)]);
        document.AddWire(TestDiagrams.Wire("w1", Attached("n1", DiagramPortSide.East), Attached("n2", DiagramPortSide.West)) with
        {
            Label = new string('x', 40),
            Routing = DiagramRouting.Straight,
        });

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var chip = Assert.IsType<ExportRectPrimitive>(Assert.Single(WithRole(scene, Role.WireLabelChip)));
        Assert.Equal((40 * ExportTestTextLayout.CharWidth(12)) + 12, chip.Rect.Width, Precision);
        Assert.True(scene.ContentBounds.Contains(World(scene, chip.Rect)));
        Assert.True(scene.ContentBounds.X < -10);
    }

    [Fact]
    public void BoundsIncludeImageCaptionsBelowAndBesideTheShape()
    {
        var document = Document([Rect("n1", 0, 0, 100, 60) with { ImageId = ImageId, ImageMode = DiagramImageMode.Fill, Label = "caption text that wraps" }]);
        AddImage(document);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var caption = Assert.IsType<ExportTextPrimitive>(Assert.Single(WithRole(scene, Role.ShapeLabel)));
        Assert.Equal(["caption text that", "wraps"], caption.Lines.Select(line => line.Text));
        Assert.Equal(64, World(scene, caption.Lines[0].Box).Y, Precision);
        Assert.True(scene.ContentBounds.X < -9);
        Assert.True(scene.ContentBounds.Bottom > 98);
    }

    [Fact]
    public void SectionTitleChipSitsInTheTopLeftCornerAtCanvasSize()
    {
        var document = Document([TestDiagrams.Section("s1", 0, 0, 300, 200) with { Label = "Ops" }]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var chip = Assert.IsType<ExportRectPrimitive>(Assert.Single(WithRole(scene, Role.SectionTitleChip)));
        var ring = Assert.IsType<ExportRectPrimitive>(Assert.Single(WithRole(scene, Role.SectionTitleRing)));
        var title = Assert.IsType<ExportTextPrimitive>(Assert.Single(WithRole(scene, Role.SectionTitle)));
        AssertRect(8, 9, (3 * ExportTestTextLayout.CharWidth(12)) + 16, 22, World(scene, chip.Rect));
        Assert.Equal(chip.Rect.Inflate(-.5), ring.Rect);
        Assert.Equal(3.5, ring.CornerRadius);
        Assert.Equal(ExportFont.SemiBoldWeight, title.Font.Weight);
        Assert.Equal(16, World(scene, title.Lines[0].Box).X, Precision);
    }

    [Fact]
    public void LongSectionTitlesAreTrimmedAndNarrowSectionsHaveNone()
    {
        var document = Document([TestDiagrams.Section("s1", 0, 0, 120, 100) with { Label = "A very long section title" }, TestDiagrams.Section("s2", 300, 0, 60, 100)]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var chip = Assert.IsType<ExportRectPrimitive>(Assert.Single(WithRole(scene, Role.SectionTitleChip)));
        var title = Assert.IsType<ExportTextPrimitive>(Assert.Single(WithRole(scene, Role.SectionTitle)));
        Assert.Equal(104, chip.Rect.Width, Precision);
        Assert.Equal("A very long s" + ExportTestTextLayout.Ellipsis, Assert.Single(title.Lines).Text);
        Assert.Equal("s1", title.SourceId);
    }

    [Fact]
    public void NodeLabelsAreCentredAndClippedToTheLabelBox()
    {
        var document = Document([Rect("n1", 0, 0, 100, 60) with { Label = "Hi" }]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var label = Assert.IsType<ExportTextPrimitive>(Assert.Single(WithRole(scene, Role.ShapeLabel)));
        var line = Assert.Single(label.Lines);
        Assert.Equal(new GeoRect(8, 4, 84, 52), World(scene, label.Clip!.Value));
        AssertRect(43, 21.25, 14, 17.5, World(scene, line.Box));
        Assert.Equal(35.25, line.Baseline + scene.Area.Y, Precision);
        Assert.Equal(ExportTextAlignment.Center, label.Alignment);
        Assert.Equal(DiagramTextMetrics.DefaultFontFamily, label.Font.Family);
        Assert.Equal(DiagramTextMetrics.DefaultFontSize, label.Font.Size);
    }

    [Fact]
    public void LabelsUseTheirOwnFontOrTheRequestDefaultScaledByRole()
    {
        var georgia = DiagramTextStyle.Plain with { FontFamily = "Georgia", FontSize = 24 };
        var document = Document(
        [
            Rect("n1", 0, 0, 200, 100) with { Label = "Own", TextStyle = georgia },
            Rect("n2", 300, 0, 200, 100) with { Label = "Default" },
            Node("n3", DiagramNodeKind.Text, 600, 0, 200, 100) with { Label = "Text", TextStyle = DiagramTextStyle.BoldOnly },
            TestDiagrams.Section("s1", 0, 300, 400, 300) with { Label = "Group" },
        ]);
        document.AddWire(TestDiagrams.Wire("w1", Loose(0, 700), Loose(400, 700)) with { Label = "own", TextStyle = georgia });
        document.AddWire(TestDiagrams.Wire("w2", Loose(0, 800), Loose(400, 800)) with { Label = "default" });

        var scene = Build(document, LightOptions(ExportFormat.Png), new DiagramTextMetrics(Mono, 21));

        Assert.Equal(new ExportFont("Georgia", 24, ExportFont.NormalWeight, false, false), Text(scene, Role.ShapeLabel, "n1").Font);
        Assert.Equal(new ExportFont(Mono, 21, ExportFont.NormalWeight, false, false), Text(scene, Role.ShapeLabel, "n2").Font);
        Assert.Equal(new ExportFont(Mono, 24, ExportFont.SemiBoldWeight, false, false), Text(scene, Role.ShapeLabel, "n3").Font);
        Assert.Equal(new ExportFont("Georgia", 24, ExportFont.NormalWeight, false, false), Text(scene, Role.WireLabel, "w1").Font);
        Assert.Equal(new ExportFont(Mono, 18, ExportFont.NormalWeight, false, false), Text(scene, Role.WireLabel, "w2").Font);
        Assert.Equal(new ExportFont(Mono, 18, ExportFont.SemiBoldWeight, false, false), Text(scene, Role.SectionTitle, "s1").Font);
        AssertChipSize((3 * ExportTestTextLayout.CharWidth(24)) + (2 * 12), 36, RectOf(scene, Role.WireLabelChip, "w1"));
        AssertChipSize((7 * ExportTestTextLayout.CharWidth(18)) + (2 * 9), 27, RectOf(scene, Role.WireLabelChip, "w2"));
        AssertChipSize((5 * ExportTestTextLayout.CharWidth(18)) + (2 * 12), 33, RectOf(scene, Role.SectionTitleChip, "s1"));
    }

    [Fact]
    public void ThemeColoursFollowTheChosenTheme()
    {
        var document = Sample();
        var light = Build(document, LightOptions(ExportFormat.Png));
        var dark = Build(document, new HashSet<string>(), ExportOptions.DefaultFor(ExportFormat.Png), PaletteTheme.Dark);

        Assert.Equal(ExportColor.FromArgb(0xFFFBFBFB), light.Background);
        Assert.Equal(ExportColor.FromArgb(0xFF1C1C1C), dark.Background);
        Assert.Equal(PaletteTheme.Dark, dark.Theme);
        AssertSection(light, "#f0f0f0", "#6b6b6b");
        AssertSection(dark, "#323232", "#a3a3a3");
        Assert.Equal(ExportColor.FromArgb(0xE4000000), Text(light, Role.ShapeLabel, "n4").Color);
        Assert.Equal(ExportColor.White, Text(dark, Role.ShapeLabel, "n4").Color);
        Assert.Equal("#c42b1c", Text(light, Role.WireLabel, "w16").Color.ToHex());
        Assert.Equal("#f0787b", Text(dark, Role.WireLabel, "w16").Color.ToHex());
        Assert.Equal(ExportColor.FromArgb(0x9E000000), Text(light, Role.WireLabel, "w13").Color);
        Assert.Equal("#e0bd3e", Text(dark, Role.SectionTitle, "n2").Color.ToHex());
    }

    [Fact]
    public void SelectionExportsTheSectionWithItsContentsAndInnerWires()
    {
        var scene = Build(Sample(), new HashSet<string> { "n2" }, SelectionOptions(), PaletteTheme.Light);

        Assert.Equal(
            [Role.Background, Role.Section, Role.Wire, Role.WireArrowHead, Role.WireArrowHead, Role.WireLabelChip, Role.WireLabel, Role.Shape, Role.ShapeLabel, Role.Shape, Role.CylinderRim, Role.ShapeLabel, Role.SectionTitleChip, Role.SectionTitleRing, Role.SectionTitle],
            scene.Primitives.Select(primitive => primitive.Role));
        Assert.Equal(["w18"], SourcesOf(scene, Role.Wire));
        Assert.Equal(["n9", "n10"], SourcesOf(scene, Role.ShapeLabel));
    }

    [Fact]
    public void SelectionKeepsLooseEndsAndSelectedWires()
    {
        var document = Document([Rect("n1", 0, 0, 40, 40), Rect("n2", 200, 0, 40, 40)]);
        document.AddWire(TestDiagrams.Wire("w1", Attached("n1"), Loose(100, 200)));
        document.AddWire(TestDiagrams.Wire("w2", Attached("n1"), Attached("n2")));
        document.AddWire(TestDiagrams.Wire("w3", Loose(0, 300), Loose(50, 300)));
        var options = SelectionOptions();

        var nodeOnly = Build(document, new HashSet<string> { "n1" }, options, PaletteTheme.Light);
        var withWire = Build(document, new HashSet<string> { "n1", "w2" }, options, PaletteTheme.Light);

        Assert.Equal(["w1"], SourcesOf(nodeOnly, Role.Wire));
        Assert.Equal(["w1", "w2"], SourcesOf(withWire, Role.Wire));
        Assert.Equal(["n1"], SourcesOf(withWire, Role.Shape));
    }

    [Fact]
    public void NothingToExportIsAnError()
    {
        var options = LightOptions(ExportFormat.Png);

        var nothingSelected = Assert.Throws<ExportException>(() => Build(Sample(), new HashSet<string>(), options with { Common = options.Common with { Scope = ExportScope.Selection } }, PaletteTheme.Light));
        var empty = Assert.Throws<ExportException>(() => Build(new DiagramDocument(), options));

        Assert.Equal(ExportProblemKind.NothingSelected, Assert.Single(nothingSelected.Details).Kind);
        Assert.Equal(ExportProblemKind.EmptyDiagram, Assert.Single(empty.Details).Kind);
        Assert.Equal("The diagram is empty, so there is nothing to export.", empty.Message);
        Assert.Equal("Nothing is selected; select what to export or export the whole diagram.", nothingSelected.Message);
    }

    [Fact]
    public void DotGridIsOptionalAndAlignedToTheWorldOrigin()
    {
        var document = Sample();
        var options = LightOptions(ExportFormat.Png);

        var plain = Build(document, options);
        var dotted = Build(document, WithCommon(options, common => common with { IncludeDots = true }));

        Assert.Empty(WithRole(plain, Role.DotGrid));
        var grid = Assert.IsType<ExportDotGridPrimitive>(dotted.Primitives[1]);
        Assert.Equal(20, grid.Spacing);
        Assert.Equal(new GeoPoint(-dotted.Area.X, -dotted.Area.Y), grid.MajorOrigin);
        Assert.Equal(new GeoRect(0, 0, dotted.Width, dotted.Height), grid.Area);
        Assert.Contains(grid.MajorOrigin, grid.MajorCenters());
        Assert.All(grid.MinorCenters(), center => Assert.Equal(0, Math.IEEERemainder(center.X - grid.MajorOrigin.X, grid.Spacing), Precision));
        Assert.True(grid.MajorCenters().Count < grid.MinorCenters().Count);
    }

    [Fact]
    public void BackgroundModesPickTheFillOrLeaveItOut()
    {
        var document = Sample();
        var png = LightOptions(ExportFormat.Png);
        var svg = LightOptions(ExportFormat.Svg);

        var transparent = Build(document, WithCommon(png, common => common with { Background = ExportBackground.Of(ExportBackgroundKind.Transparent) }));
        var white = Build(document, WithCommon(png, common => common with { Background = ExportBackground.Of(ExportBackgroundKind.White) }));
        var custom = Build(document, WithCommon(png, common => common with { Background = ExportBackground.Custom(PaletteRgb.Parse("#123456")) }));
        var svgWithout = Build(document, svg with { Svg = svg.Svg with { IncludeBackground = false } });

        Assert.Null(transparent.Background);
        Assert.Empty(WithRole(transparent, Role.Background));
        Assert.Equal(ExportSceneColors.Light.Background, ChipFill(transparent));
        Assert.Equal(ExportColor.White, white.Background);
        Assert.Equal(ExportColor.White, ChipFill(white));
        Assert.Equal("#123456", custom.Background!.Value.ToHex());
        Assert.Empty(WithRole(svgWithout, Role.Background));
    }

    [Fact]
    public void OpaqueFormatsCannotBuildATransparentScene()
    {
        var jpeg = WithCommon(LightOptions(ExportFormat.Jpeg), common => common with { Background = ExportBackground.Of(ExportBackgroundKind.Transparent) });

        Assert.Throws<ExportException>(() => Build(Sample(), jpeg));
    }

    [Fact]
    public void FillImagesSitBetweenFillAndOutlineAndAreClippedToTheShape()
    {
        var document = Document([Rect("n1", 0, 0, 100, 60) with { ImageId = ImageId, ImageMode = DiagramImageMode.Fill }]);
        AddImage(document);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        Assert.Equal([Role.Background, Role.Shape, Role.ShapeImage, Role.ShapeOutline], scene.Primitives.Select(primitive => primitive.Role));
        Assert.Null(Assert.IsType<ExportPathPrimitive>(scene.Primitives[1]).Stroke);
        var image = Assert.IsType<ExportImagePrimitive>(scene.Primitives[2]);
        Assert.Equal(ExportImageFit.Slice, image.Fit);
        Assert.NotNull(image.Clip);
        Assert.Equal(new GeoRect(0, 0, 100, 60), World(scene, image.Destination));
        AssertRect(16 / 3.0, 0, 160 / 3.0, 32, image.Source);
        Assert.Equal(ImageId, image.ImageId);
    }

    [Fact]
    public void IconImagesMeetTheirIconBox()
    {
        var document = Document([Rect("n1", 0, 0, 100, 60) with { ImageId = ImageId, ImageMode = DiagramImageMode.Icon }]);
        AddImage(document);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var image = Assert.IsType<ExportImagePrimitive>(Assert.Single(WithRole(scene, Role.ShapeImage)));
        Assert.Equal(ExportImageFit.Meet, image.Fit);
        Assert.Null(image.Clip);
        AssertRect(33.5, 16.25, 33, 16.5, World(scene, image.Destination));
        Assert.Equal(new GeoRect(0, 0, 64, 32), image.Source);
    }

    [Fact]
    public void MissingImagesGetTheCanvasPlaceholder()
    {
        var document = Document([Rect("n1", 0, 0, 100, 60) with { ImageId = "gone" }]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var placeholder = Assert.IsType<ExportPathPrimitive>(Assert.Single(WithRole(scene, Role.MissingImage)));
        Assert.Equal(ExportSceneColors.Light.TextSecondary, placeholder.Stroke!.Color);
        Assert.Empty(WithRole(scene, Role.ShapeImage));
    }

    [Fact]
    public void WireStrokesMatchTheCanvasStyles()
    {
        var scene = Build(Sample(), LightOptions(ExportFormat.Png));

        var dashed = Path(scene, Role.Wire, "w13");
        var solid = Path(scene, Role.Wire, "w12");
        var shape = Path(scene, Role.Shape, "n4");
        Assert.Equal([6d, 5], dashed.Stroke!.Dashes);
        Assert.Equal(ExportLineCap.Round, dashed.Stroke.Cap);
        Assert.False(solid.Stroke!.IsDashed);
        Assert.Equal(ExportLineJoin.Miter, shape.Stroke!.Join);
        Assert.Equal(1.5, shape.Stroke.Width);
        Assert.Equal(2, WithRole(scene, Role.WireArrowHead).Count(primitive => primitive.SourceId == "w18"));
    }

    [Fact]
    public void ShapesCrossingTheirSectionEdgeAreClippedToIt()
    {
        var document = Document([TestDiagrams.Section("s1", 0, 0, 200, 100), Rect("n1", 150, 20, 100, 40) with { ParentId = "s1", Label = "Clipped" }]);
        document.AddWire(TestDiagrams.Wire("w1", Attached("n1", DiagramPortSide.West), Loose(100, 300)));

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var group = Assert.IsType<ExportClipGroupPrimitive>(Assert.Single(scene.Primitives, primitive => primitive.Role == Role.SectionClip));
        Assert.Equal("n1", group.SourceId);
        Assert.Equal([Role.Shape, Role.ShapeLabel], group.Children.Select(child => child.Role));
        Assert.Equal([new GeoRect(0, 0, 200, 100)], group.Clip.Rects.Select(rect => World(scene, rect)));
        Assert.True(World(scene, group.Bounds).Right <= 200);
        Assert.Equal(200.5, scene.ContentBounds.Right, Precision);
        Assert.Contains(scene.Primitives, primitive => primitive.Role == Role.Wire);
        Assert.Contains(scene.Primitives, primitive => primitive.Role == Role.Section);
        Assert.Contains(scene.Primitives, primitive => primitive.Role == Role.SectionTitle);
    }

    [Fact]
    public void NestedShapesAreClippedToEveryAncestorSection()
    {
        var document = Document(
        [
            TestDiagrams.Section("outer", 0, 0, 400, 300),
            TestDiagrams.Section("inner", 200, 100, 300, 100) with { ParentId = "outer" },
            Rect("n1", 350, 120, 200, 50) with { ParentId = "inner" },
        ]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var group = Assert.IsType<ExportClipGroupPrimitive>(Assert.Single(WithRole(scene, Role.SectionClip)));
        Assert.Equal([new GeoRect(0, 0, 400, 300), new GeoRect(200, 100, 300, 100)], group.Clip.Rects.Select(rect => World(scene, rect)));
        Assert.Equal(2, WithRole(scene, Role.Section).Count(primitive => scene.Primitives.Contains(primitive)));
    }

    [Fact]
    public void SectionsSmallerThanTheirCornersStillClipTheirShapes()
    {
        var document = Document([TestDiagrams.Section("s1", TinyOrigin, TinyOrigin, TinySize, TinySize), Rect("n1", TinyOrigin + 1, TinyOrigin + 1, 50, 50) with { ParentId = "s1" }]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        var group = Assert.IsType<ExportClipGroupPrimitive>(Assert.Single(WithRole(scene, Role.SectionClip)));
        Assert.True(World(scene, group.Bounds).Right <= TinyOrigin + TinySize + ClipRounding);
    }

    [Fact]
    public void ShapesLyingOutsideTheirSectionDrawNothingAndDoNotWidenTheExport()
    {
        var document = Document(
        [
            TestDiagrams.Section("s1", 0, 0, 200, 100),
            Rect("outside", 600, 400, 100, 40) with { ParentId = "s1", Label = "Hidden" },
            Rect("crossing", 150, 20, 100, 40) with { ParentId = "s1" },
        ]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        Assert.DoesNotContain(scene.AllPrimitives(), primitive => primitive.SourceId == "outside");
        Assert.Equal("crossing", Assert.Single(WithRole(scene, Role.SectionClip)).SourceId);
        Assert.True(scene.ContentBounds.Right < 600);
        Assert.True(scene.ContentBounds.Bottom < 400);
    }

    [Fact]
    public void ShapesInSectionsThatDoNotOverlapDrawNothing()
    {
        var document = Document(
        [
            TestDiagrams.Section("outer", 0, 0, 200, 100),
            TestDiagrams.Section("inner", 300, 0, 200, 100) with { ParentId = "outer" },
            Rect("n1", 320, 20, 100, 40) with { ParentId = "inner" },
        ]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        Assert.Empty(WithRole(scene, Role.SectionClip));
        Assert.DoesNotContain(scene.AllPrimitives(), primitive => primitive.SourceId == "n1");
    }

    [Fact]
    public void ShapesWellInsideTheirSectionNeedNoClip()
    {
        var document = Document([TestDiagrams.Section("s1", 0, 0, 300, 200), Rect("n1", 50, 50, 100, 60) with { ParentId = "s1" }]);

        var scene = Build(document, LightOptions(ExportFormat.Png));

        Assert.Empty(WithRole(scene, Role.SectionClip));
        Assert.Contains(scene.Primitives, primitive => primitive.Role == Role.Shape);
    }

    [Fact]
    public void LabelsAreLaidOutWithTheCanvasWrappingRules()
    {
        var layout = new ExportTestTextLayout();
        var document = Document([Rect("n1", 0, 0, 100, 60) with { Label = "Hi" }, TestDiagrams.Section("s1", 0, 100, 300, 200)]);

        new ExportSceneBuilder(layout).Build(new ExportSceneRequest(document, new HashSet<string>(), LightOptions(ExportFormat.Png), PaletteTheme.Light, DiagramTextMetrics.Default));

        Assert.Contains(layout.Requests, request => request.Text == "Hi" && request.Wrapping == ExportTextWrapping.Wrap && request.MaxWidth == 84);
        Assert.Contains(layout.Requests, request => request.Text == ExportCanvasMetrics.UntitledSection && request.Wrapping == ExportTextWrapping.NoWrap);
    }

    private static ExportOptions SelectionOptions() => WithCommon(LightOptions(ExportFormat.Png), common => common with { Scope = ExportScope.Selection });

    private static GeoRect World(ExportScene scene, GeoRect rect) => rect.Offset(scene.Area.X, scene.Area.Y);

    private static IReadOnlyList<string?> SourcesOf(ExportScene scene, ExportPrimitiveRole role) => WithRole(scene, role).Select(primitive => primitive.SourceId).ToArray();

    private static ExportTextPrimitive Text(ExportScene scene, ExportPrimitiveRole role, string sourceId) =>
        Assert.IsType<ExportTextPrimitive>(Assert.Single(WithRole(scene, role), primitive => primitive.SourceId == sourceId));

    private static ExportRectPrimitive RectOf(ExportScene scene, ExportPrimitiveRole role, string sourceId) =>
        Assert.IsType<ExportRectPrimitive>(Assert.Single(WithRole(scene, role), primitive => primitive.SourceId == sourceId));

    private static void AssertChipSize(double width, double height, ExportRectPrimitive chip)
    {
        Assert.Equal(width, chip.Rect.Width, Precision);
        Assert.Equal(height, chip.Rect.Height, Precision);
    }

    private static ExportPathPrimitive Path(ExportScene scene, ExportPrimitiveRole role, string sourceId) =>
        Assert.IsType<ExportPathPrimitive>(Assert.Single(WithRole(scene, role), primitive => primitive.SourceId == sourceId));

    private static ExportColor? ChipFill(ExportScene scene) => Assert.IsType<ExportRectPrimitive>(WithRole(scene, Role.WireLabelChip)[0]).Fill;

    private static void AssertSection(ExportScene scene, string fill, string stroke)
    {
        var section = Assert.IsType<ExportRectPrimitive>(Assert.Single(WithRole(scene, Role.Section), primitive => primitive.SourceId == "n1"));
        Assert.Equal(fill, section.Fill!.Value.ToHex());
        Assert.Equal(140, section.Fill.Value.A);
        Assert.Equal(stroke, section.Stroke!.Color.ToHex());
        Assert.Equal(102, section.Stroke.Color.A);
        Assert.Equal(10, section.CornerRadius);
    }
}
