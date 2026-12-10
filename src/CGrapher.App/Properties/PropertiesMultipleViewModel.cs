using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Properties;

/// <summary>Pane for a multiple selection: shared colour and text style, alignment, wrapping and actions.</summary>
public sealed partial class PropertiesMultipleViewModel : ObservableObject
{
    private const int MinAlignRoots = 2;

    private readonly DiagramEditor editor;
    private readonly AppStrings strings;

    public PropertiesMultipleViewModel(DiagramEditor editor, EditorSettings settings, AppFontCatalog fonts, AppStrings strings)
    {
        this.editor = editor;
        this.strings = strings;

        // The colour row and text style keep per-pane editing state, so this pane composes its own.
        Colors = new PropertiesSwatchRowViewModel(editor, strings, PropertiesSwatchPurpose.Fill);
        TextStyle = new PropertiesTextStyleViewModel(editor, settings, fonts, strings);
        Subtitle = string.Empty;
    }

    public PropertiesSwatchRowViewModel Colors { get; }

    public PropertiesTextStyleViewModel TextStyle { get; }

    [ObservableProperty]
    public partial string Subtitle { get; private set; }

    /// <summary>Gets a value indicating whether any selected shape or wire carries text.</summary>
    [ObservableProperty]
    public partial bool IsTextVisible { get; private set; }

    [ObservableProperty]
    public partial bool IsAlignVisible { get; private set; }

    [ObservableProperty]
    public partial bool IsWrapVisible { get; private set; }

    public void Load(IReadOnlyList<DiagramNode> nodes, IReadOnlyList<DiagramWire> wires, PaletteTheme theme)
    {
        Subtitle = BuildSubtitle(nodes, wires);
        var colors = nodes.Select(node => node.Color).Concat(wires.Select(wire => wire.Color)).ToArray();
        if (colors.Length == 0)
        {
            throw new ArgumentException("A multiple selection needs at least one node or wire.", nameof(nodes));
        }

        Colors.Load(PropertiesSwatchValue.FromColors(colors.Cast<DiagramColor?>()), PaletteResolver.Swatch(colors[0], theme).Stroke, theme);
        var textStyles = nodes.Where(node => !node.IsSection).Select(node => node.TextStyle).Concat(wires.Select(wire => wire.TextStyle)).ToArray();
        IsTextVisible = textStyles.Length > 0;
        if (IsTextVisible)
        {
            TextStyle.Load(textStyles, SharedTextRole(nodes, wires), theme);
        }

        IsAlignVisible = editor.SelectionRoots.Count >= MinAlignRoots;
        IsWrapVisible = nodes.Count > 0;
    }

    // The size box names a default size only when every text target has the same role.
    private static DiagramTextRole? SharedTextRole(IReadOnlyList<DiagramNode> nodes, IReadOnlyList<DiagramWire> wires)
    {
        var roles = nodes
            .Where(node => !node.IsSection)
            .Select(DiagramTextMetrics.RoleOf)
            .Concat(wires.Select(_ => DiagramTextRole.WireLabel))
            .Distinct()
            .ToArray();
        return roles.Length == 1 ? roles[0] : null;
    }

    // Kinds with no selected item are left out, so a wire-only selection reads "3 wires" rather than "0 shapes · 3 wires".
    private string BuildSubtitle(IReadOnlyList<DiagramNode> nodes, IReadOnlyList<DiagramWire> wires)
    {
        var sections = nodes.Count(node => node.IsSection);
        var parts = new List<string>();
        if (nodes.Count > sections)
        {
            parts.Add(strings.Plural(nodes.Count - sections, CountKeys.Shape));
        }

        if (sections > 0)
        {
            parts.Add(strings.Plural(sections, CountKeys.Section));
        }

        if (wires.Count > 0)
        {
            parts.Add(strings.Plural(wires.Count, CountKeys.Wire));
        }

        return string.Join(PropertiesText.Separator, parts);
    }

    [RelayCommand]
    private void AlignLeft() => editor.Align(DiagramEditorAlignMode.Left);

    [RelayCommand]
    private void AlignCenter() => editor.Align(DiagramEditorAlignMode.HorizontalCenter);

    [RelayCommand]
    private void AlignRight() => editor.Align(DiagramEditorAlignMode.Right);

    [RelayCommand]
    private void AlignTop() => editor.Align(DiagramEditorAlignMode.Top);

    [RelayCommand]
    private void AlignMiddle() => editor.Align(DiagramEditorAlignMode.VerticalMiddle);

    [RelayCommand]
    private void AlignBottom() => editor.Align(DiagramEditorAlignMode.Bottom);

    [RelayCommand]
    private void WrapInSection() => editor.WrapInSection();

    [RelayCommand]
    private void Duplicate() => editor.Duplicate();

    [RelayCommand]
    private void Delete() => editor.DeleteSelection();
}
