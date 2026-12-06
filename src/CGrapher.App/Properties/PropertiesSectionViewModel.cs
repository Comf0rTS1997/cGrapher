using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Properties;

/// <summary>Pane for one selected section: name, colour, layout and the remove/delete choice.</summary>
public sealed partial class PropertiesSectionViewModel : ObservableObject
{
    private const string SubtitleKey = "PropertiesSectionSubtitle";
    private const string NoteKey = "PropertiesSectionNote";
    private const string ItemCountKey = "CountItem";

    private readonly DiagramEditor editor;
    private readonly AppStrings strings;
    private readonly PropertiesText text;

    public PropertiesSectionViewModel(DiagramEditor editor, AppStrings strings, PropertiesText text)
    {
        this.editor = editor;
        this.strings = strings;
        this.text = text;

        // The name box, colour row and layout keep per-pane editing state, so this pane composes its own.
        Name = new PropertiesLabelViewModel(editor);
        Colors = new PropertiesSwatchRowViewModel(editor, strings, PropertiesSwatchPurpose.Fill);
        Layout = new PropertiesLayoutViewModel(editor);
        Title = string.Empty;
        Subtitle = string.Empty;
        Note = string.Empty;
    }

    public PropertiesLabelViewModel Name { get; }

    public PropertiesSwatchRowViewModel Colors { get; }

    public PropertiesLayoutViewModel Layout { get; }

    [ObservableProperty]
    public partial string Title { get; private set; }

    [ObservableProperty]
    public partial string Subtitle { get; private set; }

    /// <summary>Gets the note explaining the difference between removing and deleting the section.</summary>
    [ObservableProperty]
    public partial string Note { get; private set; }

    public void Load(DiagramNode section, PaletteTheme theme)
    {
        var items = strings.Plural(editor.Document.Nodes.Count(node => node.ParentId == section.Id), ItemCountKey);
        Title = text.SectionName(section);
        Subtitle = strings.Format(SubtitleKey, items);
        Note = strings.Format(NoteKey, items);
        Name.Load(section.Id, section.Label);
        Colors.Load(PropertiesSwatchValue.Of(section.Color), PaletteResolver.Swatch(section.Color, theme).Stroke, theme);
        Layout.Load(section);
    }

    public void EndEdits() => Name.EndEdit();

    [RelayCommand]
    private void RemoveSection() => editor.RemoveSections();

    [RelayCommand]
    private void Delete() => editor.DeleteSelection();
}
