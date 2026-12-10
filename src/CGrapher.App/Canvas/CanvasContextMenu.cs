using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Canvas;

/// <summary>Builds the canvas context menus with the design's items, order and shortcut texts.</summary>
internal sealed class CanvasContextMenu(DiagramEditor editor, CanvasViewState viewState, AppStrings strings, Action<string> editLabel, Style dangerIconStyle)
{
    // Each item reads its text from "CanvasMenu<Name>" and, when it has one, its shortcut from "CanvasMenu<Name>Shortcut".
    private const string KeyPrefix = "CanvasMenu";
    private const string ShortcutSuffix = "Shortcut";

    // Segoe Fluent Icons glyphs, matching the app menu's icon set.
    private const string EditGlyph = "";
    private const string RenameGlyph = "";
    private const string CutGlyph = "";
    private const string CopyGlyph = "";
    private const string DuplicateGlyph = "";
    private const string SectionGlyph = "";
    private const string OpenSectionGlyph = "";
    private const string FrontGlyph = "";
    private const string BackGlyph = "";
    private const string DeleteGlyph = "";
    private const string PasteGlyph = "";
    private const string SelectAllGlyph = "";
    private const string ShapeGlyph = "";
    private const string TextGlyph = "";
    private const string FitGlyph = "";
    private const string ZoomGlyph = "";

    private enum Item
    {
        EditText,
        Rename,
        Cut,
        Copy,
        Duplicate,
        WrapInSection,
        RemoveSection,
        BringToFront,
        SendToBack,
        Delete,
        Paste,
        SelectAll,
        AddShape,
        AddText,
        AddSection,
        ZoomToFit,
        ResetZoom,
    }

    /// <summary>Item menu for a node, wire or section (already selected), or the canvas menu for empty space.</summary>
    public MenuFlyout Build(CanvasContextMenuRequestedEventArgs request) =>
        request.Target == CanvasContextTarget.Canvas ? BuildCanvasMenu(request.WorldPoint) : BuildItemMenu(request);

    private MenuFlyout BuildItemMenu(CanvasContextMenuRequestedEventArgs request)
    {
        var nodes = editor.SelectedNodes;
        var single = editor.SelectedIds.Count == 1;
        var hasNodes = nodes.Count > 0;
        var hasSection = nodes.Any(node => node.IsSection);
        var canCopy = editor.CanCopy;
        var menu = new MenuFlyout();
        var renames = hasSection && single;
        Add(menu, renames ? Item.Rename : Item.EditText, renames ? RenameGlyph : EditGlyph, true, single, () => editLabel(editor.SelectedIds.First()));
        menu.Items.Add(new MenuFlyoutSeparator());
        Add(menu, Item.Cut, CutGlyph, true, canCopy, editor.Cut);
        Add(menu, Item.Copy, CopyGlyph, true, canCopy, editor.Copy);

        // A section body is a place to paste into, like the canvas around it.
        if (request.Target == CanvasContextTarget.Section)
        {
            Add(menu, Item.Paste, PasteGlyph, true, editor.CanPaste, () => editor.PasteAt(request.WorldPoint));
        }

        Add(menu, Item.Duplicate, DuplicateGlyph, true, canCopy, editor.Duplicate);
        menu.Items.Add(new MenuFlyoutSeparator());
        Add(menu, Item.WrapInSection, SectionGlyph, true, hasNodes, () => editor.WrapInSection());
        if (hasSection)
        {
            Add(menu, Item.RemoveSection, OpenSectionGlyph, true, true, editor.RemoveSections);
        }

        menu.Items.Add(new MenuFlyoutSeparator());
        Add(menu, Item.BringToFront, FrontGlyph, true, hasNodes, editor.BringToFront);
        Add(menu, Item.SendToBack, BackGlyph, true, hasNodes, editor.SendToBack);
        menu.Items.Add(new MenuFlyoutSeparator());
        var delete = Add(menu, Item.Delete, DeleteGlyph, true, true, editor.DeleteSelection);
        delete.Icon.Style = dangerIconStyle;
        return menu;
    }

    private MenuFlyout BuildCanvasMenu(GeoPoint world)
    {
        var menu = new MenuFlyout();
        Add(menu, Item.Paste, PasteGlyph, true, editor.CanPaste, () => editor.PasteAt(world));
        Add(menu, Item.SelectAll, SelectAllGlyph, true, true, editor.SelectAll);
        menu.Items.Add(new MenuFlyoutSeparator());
        Add(menu, Item.AddShape, ShapeGlyph, false, true, () => AddNodeAt(DiagramNodeKind.RoundedRectangle, world));
        Add(menu, Item.AddText, TextGlyph, false, true, () => AddNodeAt(DiagramNodeKind.Text, world));
        Add(menu, Item.AddSection, SectionGlyph, false, true, () => AddNodeAt(DiagramNodeKind.Section, world));
        menu.Items.Add(new MenuFlyoutSeparator());
        Add(menu, Item.ZoomToFit, FitGlyph, true, true, viewState.RequestFit);
        Add(menu, Item.ResetZoom, ZoomGlyph, true, true, viewState.RequestReset);
        return menu;
    }

    // Like the design, a node added from the menu opens its label for typing.
    private void AddNodeAt(DiagramNodeKind kind, GeoPoint world) => editLabel(editor.AddNode(kind, world).Id);

    private MenuFlyoutItem Add(MenuFlyout menu, Item name, string glyph, bool hasShortcut, bool enabled, Action action)
    {
        var item = new MenuFlyoutItem
        {
            Text = strings.Get(KeyPrefix + name),
            Icon = new FontIcon { Glyph = glyph },
            Command = new RelayCommand(action, () => enabled),
        };

        if (hasShortcut)
        {
            item.KeyboardAcceleratorTextOverride = strings.Get(KeyPrefix + name + ShortcutSuffix);
        }

        menu.Items.Add(item);
        return item;
    }
}
