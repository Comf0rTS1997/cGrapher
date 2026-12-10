using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Properties;

/// <summary>Font family and size, bold, italic and underline toggles plus the font colour row for the selected text targets.</summary>
public sealed partial class PropertiesTextStyleViewModel : ObservableObject
{
    private const string FontDefaultFormatKey = "PropertiesFontDefaultFormat";
    private const string FontDefaultKey = "PropertiesFontDefault";
    private const string FontMixedKey = "PropertiesFontMixed";

    private readonly DiagramEditor editor;

    public PropertiesTextStyleViewModel(DiagramEditor editor, EditorSettings settings, AppFontCatalog fonts, AppStrings strings)
    {
        this.editor = editor;

        // The font boxes and the font colour row keep their own state, so each text style composes them.
        var fontText = new PropertiesFontText(strings.Get(FontDefaultFormatKey), strings.Get(FontDefaultKey), strings.Get(FontMixedKey));
        Font = new PropertiesFontViewModel(editor, settings, fonts, fontText);
        FontColors = new PropertiesSwatchRowViewModel(editor, strings, PropertiesSwatchPurpose.Text);
    }

    public PropertiesFontViewModel Font { get; }

    public PropertiesSwatchRowViewModel FontColors { get; }

    /// <summary>Gets a value indicating whether every target is bold.</summary>
    [ObservableProperty]
    public partial bool IsBold { get; private set; }

    [ObservableProperty]
    public partial bool IsItalic { get; private set; }

    [ObservableProperty]
    public partial bool IsUnderline { get; private set; }

    /// <summary>Shows the targets' text style; sharedRole is the text role every target has, or null when the roles differ.</summary>
    public void Load(DiagramTextStyle[] styles, DiagramTextRole? sharedRole, PaletteTheme theme)
    {
        if (styles.Length == 0)
        {
            throw new ArgumentException("Text style needs at least one text target.", nameof(styles));
        }

        Font.Load(styles, sharedRole);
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
