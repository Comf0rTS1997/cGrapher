using System.Collections.ObjectModel;
using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CommunityToolkit.Mvvm.ComponentModel;
using UiColor = Windows.UI.Color;

namespace CGrapher.App.Properties;

/// <summary>A wrapping row of palette and document colours plus the custom-colour "+", applied to the selection.</summary>
public sealed partial class PropertiesSwatchRowViewModel : ObservableObject
{
    private const string AutomaticNameKey = "PropertiesSwatchAutomatic";
    private const string AddNameKey = "PropertiesSwatchCustom";

    private readonly DiagramEditor editor;
    private readonly AppStrings strings;
    private readonly PropertiesSwatchPurpose purpose;
    private PaletteTheme theme;

    public PropertiesSwatchRowViewModel(DiagramEditor editor, AppStrings strings, PropertiesSwatchPurpose purpose)
    {
        this.editor = editor;
        this.strings = strings;
        this.purpose = purpose;
    }

    public ObservableCollection<PropertiesSwatchViewModel> Swatches { get; } = [];

    /// <summary>Gets the colour the custom picker opens with: the first target's current colour.</summary>
    [ObservableProperty]
    public partial UiColor PickerColor { get; private set; }

    public void Load(PropertiesSwatchValue value, PaletteRgb pickerColor, PaletteTheme currentTheme)
    {
        theme = currentTheme;
        SyncSwatches(editor.Document.CustomColors);
        foreach (var swatch in Swatches)
        {
            swatch.Update(currentTheme, value);
        }

        PickerColor = PropertiesColorConversion.ToUiColor(pickerColor);
    }

    /// <summary>Remembers the picked colour in the document and applies it to the selection.</summary>
    public void AddCustomColor(UiColor color)
    {
        var added = editor.AddCustomColor(PropertiesColorConversion.ToPaletteRgb(color), theme);
        Apply(added);
    }

    private void Apply(DiagramColor? color)
    {
        if (purpose == PropertiesSwatchPurpose.Text)
        {
            editor.SetTextColor(color);
            return;
        }

        editor.SetColor(color ?? throw new InvalidOperationException("Fill and line colours cannot be automatic."));
    }

    private void SyncSwatches(IReadOnlyList<DiagramColor> customColors)
    {
        var colors = PaletteResolver.Keys.Select(DiagramColor.FromKey).Concat(customColors).ToArray();
        var current = Swatches.Where(swatch => swatch.Kind == PropertiesSwatchKind.Color).Select(swatch => swatch.Color!.Value);
        if (Swatches.Count > 0 && current.SequenceEqual(colors))
        {
            return;
        }

        Swatches.Clear();
        if (purpose == PropertiesSwatchPurpose.Text)
        {
            Swatches.Add(PropertiesSwatchViewModel.Automatic(strings.Get(AutomaticNameKey), Apply));
        }

        foreach (var color in colors)
        {
            Swatches.Add(PropertiesSwatchViewModel.ForColor(color, purpose, Apply));
        }

        Swatches.Add(PropertiesSwatchViewModel.AddCustom(strings.Get(AddNameKey), purpose));
    }
}
