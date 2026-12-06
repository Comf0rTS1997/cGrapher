using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UiColor = Windows.UI.Color;

namespace CGrapher.App.Properties;

/// <summary>One swatch in a colour row, resolved for the current theme.</summary>
public sealed partial class PropertiesSwatchViewModel : ObservableObject
{
    private readonly PropertiesSwatchPurpose purpose;
    private readonly Action<DiagramColor?> apply;

    private PropertiesSwatchViewModel(PropertiesSwatchKind kind, DiagramColor? color, string name, PropertiesSwatchPurpose purpose, Action<DiagramColor?> apply)
    {
        Kind = kind;
        Color = color;
        Name = name;
        this.purpose = purpose;
        this.apply = apply;
    }

    public PropertiesSwatchKind Kind { get; }

    /// <summary>Gets the colour applied by this swatch; null for the automatic and add swatches.</summary>
    public DiagramColor? Color { get; }

    /// <summary>Gets the tooltip and accessible name.</summary>
    public string Name { get; }

    [ObservableProperty]
    public partial UiColor FillColor { get; private set; }

    [ObservableProperty]
    public partial UiColor StrokeColor { get; private set; }

    [ObservableProperty]
    public partial bool IsSelected { get; private set; }

    public static PropertiesSwatchViewModel ForColor(DiagramColor color, PropertiesSwatchPurpose purpose, Action<DiagramColor?> apply) =>
        new(PropertiesSwatchKind.Color, color, PaletteResolver.DisplayName(color), purpose, apply);

    public static PropertiesSwatchViewModel Automatic(string name, Action<DiagramColor?> apply) =>
        new(PropertiesSwatchKind.Automatic, null, name, PropertiesSwatchPurpose.Text, apply);

    public static PropertiesSwatchViewModel AddCustom(string name, PropertiesSwatchPurpose purpose) =>
        new(PropertiesSwatchKind.Add, null, name, purpose, NotApplicable);

    /// <summary>Re-resolves the colours for the theme and marks the swatch matching the targets' shared colour.</summary>
    public void Update(PaletteTheme theme, PropertiesSwatchValue value)
    {
        IsSelected = Kind != PropertiesSwatchKind.Add && value.IsUniform && value.Color == Color;
        if (Color is not { } color)
        {
            return;
        }

        if (purpose == PropertiesSwatchPurpose.Text)
        {
            var text = PropertiesColorConversion.ToUiColor(PaletteResolver.TextColor(color, theme)!.Value);
            FillColor = text;
            StrokeColor = text;
            return;
        }

        var swatch = PaletteResolver.Swatch(color, theme);
        FillColor = PropertiesColorConversion.ToUiColor(swatch.Fill);
        StrokeColor = PropertiesColorConversion.ToUiColor(swatch.Stroke);
    }

    [RelayCommand]
    private void Apply() => apply(Color);

    private static void NotApplicable(DiagramColor? color) =>
        throw new InvalidOperationException("The add swatch opens the colour picker and applies nothing itself.");
}
