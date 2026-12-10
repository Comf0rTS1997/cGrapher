using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class EditorFormatTests
{
    [Fact]
    public void NewNodesGetTheDesignDefaults()
    {
        var editor = NewEditor();

        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var text = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(0, 300));
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(2000, 0));

        Assert.Equal((DiagramColor.Blue, false), (shape.Color, shape.TextStyle.Bold));
        Assert.Equal((DiagramColor.Gray, true), (text.Color, text.TextStyle.Bold));
        Assert.Equal((DiagramColor.Gray, "Section 1"), (section.Color, section.Label));
    }

    [Fact]
    public void FormatToggleTurnsAllOnUnlessAllAreOn()
    {
        var editor = NewEditor();
        var text = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(0, 300));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var wire = editor.AddWireWithLooseEnd(Attached(shape.Id), new GeoPoint(500, 0));
        editor.Select([text.Id, shape.Id, wire.Id]);

        editor.ToggleTextFormat(DiagramEditorTextFormat.Bold);
        Assert.True(editor.Document.GetNode(text.Id).TextStyle.Bold);
        Assert.True(editor.Document.GetNode(shape.Id).TextStyle.Bold);
        Assert.True(editor.Document.GetWire(wire.Id).TextStyle.Bold);

        editor.ToggleTextFormat(DiagramEditorTextFormat.Bold);
        Assert.False(editor.Document.GetNode(text.Id).TextStyle.Bold);
        Assert.False(editor.Document.GetWire(wire.Id).TextStyle.Bold);

        editor.ToggleTextFormat(DiagramEditorTextFormat.Underline);
        editor.ToggleTextFormat(DiagramEditorTextFormat.Italic);
        Assert.Equal(new DiagramTextStyle(false, true, true, null), editor.Document.GetNode(shape.Id).TextStyle);
    }

    [Fact]
    public void SectionsAreNotTextTargets()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));
        editor.Select([section.Id, shape.Id]);

        editor.ToggleTextFormat(DiagramEditorTextFormat.Bold);
        editor.SetTextColor(DiagramColor.FromKey(PaletteKey.Red));

        Assert.Equal(DiagramTextStyle.Plain, editor.Document.GetNode(section.Id).TextStyle);
        Assert.Equal(new DiagramTextStyle(true, false, false, DiagramColor.FromKey(PaletteKey.Red)), editor.Document.GetNode(shape.Id).TextStyle);

        editor.SetTextColor(null);
        Assert.Null(editor.Document.GetNode(shape.Id).TextStyle.TextColor);
    }

    [Fact]
    public void FontFamilyAndSizeApplyToTextTargetsAsOneUndoStepEach()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(2000, 0));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var text = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(0, 300));
        var wire = editor.AddWireWithLooseEnd(Attached(shape.Id), new GeoPoint(500, 0));
        editor.Select([section.Id, shape.Id, text.Id, wire.Id]);
        editor.MarkSaved();

        editor.SetFontFamily("Georgia");
        editor.SetFontSize(20);

        Assert.All(TargetStyles(editor, shape.Id, text.Id, wire.Id), style => Assert.Equal(("Georgia", 20d), (style.FontFamily, style.FontSize)));
        Assert.True(editor.Document.GetNode(text.Id).TextStyle.Bold);
        Assert.Equal(DiagramTextStyle.Plain, editor.Document.GetNode(section.Id).TextStyle);

        editor.Undo();
        Assert.All(TargetStyles(editor, shape.Id, text.Id, wire.Id), style => Assert.Equal(("Georgia", (double?)null), (style.FontFamily, style.FontSize)));
        editor.Undo();
        Assert.All(TargetStyles(editor, shape.Id, text.Id, wire.Id), style => Assert.Null(style.FontFamily));
        Assert.False(editor.IsDirty);
        editor.Redo();
        Assert.All(TargetStyles(editor, shape.Id, text.Id, wire.Id), style => Assert.Equal("Georgia", style.FontFamily));
    }

    [Fact]
    public void NullFontsReturnToTheDefaultAndSizesClampToTheRange()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        editor.SetFontFamily("Georgia");
        editor.SetFontSize(300);
        Assert.Equal(DiagramTextStyle.MaxFontSize, editor.Document.GetNode(shape.Id).TextStyle.FontSize);

        editor.SetFontSize(1);
        Assert.Equal(DiagramTextStyle.MinFontSize, editor.Document.GetNode(shape.Id).TextStyle.FontSize);

        editor.SetFontFamily(null);
        editor.SetFontSize(null);
        Assert.Equal(DiagramTextStyle.Plain, editor.Document.GetNode(shape.Id).TextStyle);
        Assert.Throws<ArgumentException>(() => editor.SetFontFamily("  "));
        Assert.Throws<ArgumentOutOfRangeException>(() => editor.SetFontSize(double.NaN));
    }

    [Fact]
    public void FormatAndColourChangesKeepTheFonts()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        editor.SetFontFamily("Georgia");
        editor.SetFontSize(18);

        editor.ToggleTextFormat(DiagramEditorTextFormat.Bold);
        editor.ToggleTextFormat(DiagramEditorTextFormat.Italic);
        editor.ToggleTextFormat(DiagramEditorTextFormat.Underline);
        editor.SetTextColor(DiagramColor.FromKey(PaletteKey.Red));

        var expected = new DiagramTextStyle(true, true, true, DiagramColor.FromKey(PaletteKey.Red)) with { FontFamily = "Georgia", FontSize = 18 };
        Assert.Equal(expected, editor.Document.GetNode(shape.Id).TextStyle);
    }

    [Fact]
    public void SelectedTextStylesSummariseToASharedOrMixedFont()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var b = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(600, 0));
        editor.SetFontSize(24);
        editor.Select([a.Id, b.Id]);
        editor.SetFontFamily("Georgia");

        var summary = DiagramTextFontSummary.Of(TargetStyles(editor, a.Id, b.Id));

        Assert.Equal(new DiagramTextFontSummary(true, "Georgia", false, null), summary);
    }

    [Fact]
    public void ColourAppliesToNodesAndWiresAndDrivesTheNextShapeColour()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var wire = editor.AddWireWithLooseEnd(Attached(shape.Id), new GeoPoint(500, 0));

        editor.SetColor(DiagramColor.FromKey(PaletteKey.Red));
        Assert.Equal(DiagramColor.FromKey(PaletteKey.Red), editor.Document.GetWire(wire.Id).Color);
        Assert.Equal(DiagramColor.Blue, editor.LastNodeColor);

        editor.Select([shape.Id, wire.Id]);
        editor.SetColor(DiagramColor.FromKey(PaletteKey.Teal));
        var next = editor.AddNode(DiagramNodeKind.Hexagon, new GeoPoint(0, 500));

        Assert.Equal(DiagramColor.FromKey(PaletteKey.Teal), editor.Document.GetNode(shape.Id).Color);
        Assert.Equal(DiagramColor.FromKey(PaletteKey.Teal), next.Color);
    }

    [Fact]
    public void CustomColoursAreDeduplicatedAndLimitedToTheNewestSixteen()
    {
        var editor = NewEditor();

        for (byte i = 0; i < 18; i++)
        {
            editor.AddCustomColor(new PaletteRgb(i, i, i), PaletteTheme.Light);
        }

        editor.AddCustomColor(new PaletteRgb(17, 17, 17), PaletteTheme.Light);

        Assert.Equal(DiagramDocument.CustomColorLimit, editor.Document.CustomColors.Count);
        Assert.Equal(DiagramColor.FromRgb(new PaletteRgb(2, 2, 2)), editor.Document.CustomColors[0]);
        Assert.Equal(DiagramColor.FromRgb(new PaletteRgb(17, 17, 17)), editor.Document.CustomColors[^1]);
    }

    [Fact]
    public void CustomColourEqualToAThemeStrokeIsNotRemembered()
    {
        var editor = NewEditor();
        var lightBlueStroke = PaletteRgb.Parse("#0f6cbd");

        var color = editor.AddCustomColor(lightBlueStroke, PaletteTheme.Light);
        Assert.Empty(editor.Document.CustomColors);
        Assert.True(color.IsCustom);

        editor.AddCustomColor(lightBlueStroke, PaletteTheme.Dark);
        Assert.Single(editor.Document.CustomColors);
    }

    [Fact]
    public void ImageNodeIsSizedFromPixelsAndFilled()
    {
        var editor = NewEditor();
        var imageId = editor.AddImage(PngImage(400, 100), "image/png");

        var wide = editor.AddImageNode(new GeoPoint(0, 0), imageId, 400, 100, "banner");
        var sliver = editor.AddImageNode(new GeoPoint(1000, 0), imageId, 1000, 10, "line");

        AssertRect(-100, -20, 200, 50, wide.Bounds);
        Assert.Equal((DiagramNodeKind.RoundedRectangle, DiagramColor.Gray, "banner"), (wide.Kind, wide.Color, wide.Label));
        Assert.Equal((imageId, DiagramImageMode.Fill), (wide.ImageId, wide.ImageMode));
        Assert.Equal(24, sliver.Height);
    }

    [Fact]
    public void ImagesCanBeSetSwitchedAndRemovedOnShapesOnly()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(2000, 0));
        var shape = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(0, 0));
        var imageId = editor.AddImage(JpegImage(40, 30), "image/jpeg");
        editor.Select([section.Id, shape.Id]);

        editor.SetImage(imageId);
        Assert.Null(editor.Document.GetNode(section.Id).ImageId);
        Assert.Equal((imageId, DiagramImageMode.Icon), (editor.Document.GetNode(shape.Id).ImageId, editor.Document.GetNode(shape.Id).ImageMode));

        editor.SetImageMode(DiagramImageMode.Fill);
        editor.RemoveImage();
        editor.SetImage(imageId);

        Assert.Equal(DiagramImageMode.Fill, editor.Document.GetNode(shape.Id).ImageMode);
        Assert.Throws<InvalidOperationException>(() => editor.SetNodeImage(section.Id, imageId));
        Assert.Throws<ArgumentException>(() => editor.SetImage("missing"));
    }

    private static DiagramTextStyle[] TargetStyles(DiagramEditor editor, params string[] ids) =>
        [.. ids.Select(id => editor.Document.FindNode(id)?.TextStyle ?? editor.Document.GetWire(id).TextStyle)];
}
