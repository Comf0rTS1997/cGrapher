using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Properties;

/// <summary>Bold, italic and underline toggles plus the font colour row for the selected text targets.</summary>
public sealed partial class PropertiesTextStyleViewModel : ObservableObject
{
    private readonly DiagramEditor editor;

    public PropertiesTextStyleViewModel(DiagramEditor editor, AppStrings strings)
    {
        this.editor = editor;

        // The font colour row keeps its own swatch state, so each text style composes one.
        FontColors = new PropertiesSwatchRowViewModel(editor, strings, PropertiesSwatchPurpose.Text);
    }

    public PropertiesSwatchRowViewModel FontColors { get; }

    /// <summary>Gets a value indicating whether every target is bold.</summary>
    [ObservableProperty]
    public partial bool IsBold { get; private set; }

    [ObservableProperty]
    public partial bool IsItalic { get; private set; }

    [ObservableProperty]
    public partial bool IsUnderline { get; private set; }

    public void Load(DiagramTextStyle[] styles, PaletteTheme theme)
    {
        if (styles.Length == 0)
        {
            throw new ArgumentException("Text style needs at least one text target.", nameof(styles));
        }

        IsBold = styles.All(style => style.Bold);
        IsItalic = styles.All(style => style.Italic);
        IsUnderline = styles.All(style => style.Underline);
        var pickerColor = PaletteResolver.TextColor(styles[0].TextColor, theme) ?? PaletteResolver.DefaultTextColor(theme);
        FontColors.Load(PropertiesSwatchValue.FromColors(styles.Select(style => style.TextColor)), pickerColor, theme);
    }

    [RelayCommand]
    private void ToggleBold() => editor.ToggleTextFormat(DiagramEditorTextFormat.Bold);

    [RelayCommand]
    private void ToggleItalic() => editor.ToggleTextFormat(DiagramEditorTextFormat.Italic);

    [RelayCommand]
    private void ToggleUnderline() => editor.ToggleTextFormat(DiagramEditorTextFormat.Underline);
}
