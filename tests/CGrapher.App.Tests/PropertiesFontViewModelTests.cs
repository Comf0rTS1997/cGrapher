using System.Globalization;
using CGrapher.App.Common;
using CGrapher.App.Properties;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Serialization;
using CGrapher.Core.Settings;

namespace CGrapher.App.Tests;

public sealed class PropertiesFontViewModelTests
{
    private const string DefaultFormat = "Default ({0})";
    private const string DefaultText = "Default";
    private const string MixedText = "Mixed";

    private readonly EditorSettings settings = new();
    private readonly AppFontCatalog catalog = new(() => ["Consolas", "Georgia"]);
    private readonly DiagramEditor editor;
    private readonly PropertiesFontViewModel font;

    public PropertiesFontViewModelTests()
    {
        editor = new DiagramEditor(settings, new DiagramFileSerializer());
        font = new PropertiesFontViewModel(editor, settings, catalog, new PropertiesFontText(DefaultFormat, DefaultText, MixedText));

        // Like the pane, the boxes reload after every editor change.
        editor.Changed += (_, _) => Reload();
    }

    [Fact]
    public void TheFirstEntryNamesTheDefaultFamilyAndFollowsTheSetting()
    {
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        editor.Select(shape.Id);

        Assert.Equal("Default (Segoe UI Variable Text)", font.FamilyOptions[0]);
        Assert.Equal(0, font.FamilyIndex);

        settings.DefaultFontFamily = "Georgia";

        Assert.Equal("Default (Georgia)", font.FamilyOptions[0]);
        Assert.Equal(catalog.Families.Count + 1, font.FamilyOptions.Count);
        Assert.Equal(0, font.FamilyIndex);
        Assert.Null(editor.Document.GetNode(shape.Id).TextStyle.FontFamily);
    }

    [Fact]
    public void ChoosingAFamilyIsOneUndoStepAndTheDefaultEntryResetsIt()
    {
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        editor.Select(shape.Id);
        var consolas = FamilyEntry("Consolas");

        font.FamilyIndex = consolas;

        Assert.Equal("Consolas", editor.Document.GetNode(shape.Id).TextStyle.FontFamily);
        Assert.Equal(consolas, font.FamilyIndex);
        editor.Undo();
        Assert.Null(editor.Document.GetNode(shape.Id).TextStyle.FontFamily);
        Assert.Equal(0, font.FamilyIndex);

        editor.Redo();
        font.FamilyIndex = 0;
        Assert.Null(editor.Document.GetNode(shape.Id).TextStyle.FontFamily);
    }

    [Fact]
    public void AnUnlistedFamilyShowsItsNameAndDifferingFamiliesShowMixed()
    {
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var b = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(600, 0));
        editor.Select(a.Id);
        editor.SetFontFamily("Not Installed");

        Assert.Equal(-1, font.FamilyIndex);
        Assert.Equal("Not Installed", font.FamilyPlaceholder);

        editor.Select([a.Id, b.Id]);
        Assert.Equal(-1, font.FamilyIndex);
        Assert.Equal(MixedText, font.FamilyPlaceholder);

        font.FamilyIndex = FamilyEntry("Georgia");
        Assert.All([a.Id, b.Id], id => Assert.Equal("Georgia", editor.Document.GetNode(id).TextStyle.FontFamily));
    }

    [Fact]
    public void AnEmptySizeBoxShowsTheDefaultSizeOfTheTextRole()
    {
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var text = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(0, 300));
        var other = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(600, 0));
        var wire = editor.AddWire(new DiagramWireEnd.Attached(shape.Id, null), new DiagramWireEnd.Attached(other.Id, null));

        editor.Select(shape.Id);
        Assert.True(double.IsNaN(font.FontSize));
        Assert.Equal("Default (14)", font.SizePlaceholder);

        editor.Select(text.Id);
        Assert.Equal("Default (16)", font.SizePlaceholder);

        editor.Select(wire.Id);
        Assert.Equal("Default (12)", font.SizePlaceholder);

        settings.DefaultFontSize = 15;
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, DefaultFormat, 12.9), font.SizePlaceholder);

        editor.Select([shape.Id, wire.Id]);
        Assert.Equal(DefaultText, font.SizePlaceholder);
    }

    [Fact]
    public void ATypedSizeIsClampedAndOneUndoStepAndClearingTheBoxReturnsToTheDefault()
    {
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        editor.Select(shape.Id);

        font.FontSize = 20;
        Assert.Equal(20, editor.Document.GetNode(shape.Id).TextStyle.FontSize);
        editor.Undo();
        Assert.Null(editor.Document.GetNode(shape.Id).TextStyle.FontSize);
        Assert.True(double.IsNaN(font.FontSize));

        font.FontSize = 100;
        Assert.Equal(DiagramTextStyle.MaxFontSize, editor.Document.GetNode(shape.Id).TextStyle.FontSize);
        Assert.Equal(DiagramTextStyle.MaxFontSize, font.FontSize);

        font.FontSize = double.NaN;
        Assert.Null(editor.Document.GetNode(shape.Id).TextStyle.FontSize);
        Assert.Equal("Default (14)", font.SizePlaceholder);
    }

    [Fact]
    public void DifferingSizesShowMixedUntilASizeIsTyped()
    {
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var b = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(600, 0));
        editor.Select(a.Id);
        editor.SetFontSize(20);
        editor.Select([a.Id, b.Id]);

        Assert.True(double.IsNaN(font.FontSize));
        Assert.Equal(MixedText, font.SizePlaceholder);

        font.FontSize = 18;

        Assert.All([a.Id, b.Id], id => Assert.Equal(18, editor.Document.GetNode(id).TextStyle.FontSize));
        Assert.Equal(18, font.FontSize);
    }

    private int FamilyEntry(string family) => catalog.IndexOf(family) + 1;

    private void Reload()
    {
        var nodes = editor.SelectedNodes.Where(node => !node.IsSection).ToArray();
        var wires = editor.SelectedWires;
        var styles = nodes.Select(node => node.TextStyle).Concat(wires.Select(wire => wire.TextStyle)).ToArray();
        if (styles.Length == 0)
        {
            return;
        }

        var roles = nodes.Select(DiagramTextMetrics.RoleOf).Concat(wires.Select(_ => DiagramTextRole.WireLabel)).Distinct().ToArray();
        font.Load(styles, roles.Length == 1 ? roles[0] : null);
    }
}
