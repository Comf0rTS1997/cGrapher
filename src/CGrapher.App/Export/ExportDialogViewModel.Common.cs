using CGrapher.Core.Export;
using CGrapher.Core.Palette;
using Windows.UI;

namespace CGrapher.App.Export;

public sealed partial class ExportDialogViewModel
{
    // Choice orders of the dialog's segmented controls and combo boxes.
    private static readonly ExportScope[] scopes = [ExportScope.WholeDiagram, ExportScope.Selection];
    private static readonly ExportTheme[] themes = [ExportTheme.Light, ExportTheme.Dark, ExportTheme.FollowApp];
    private static readonly ExportBackgroundKind[] backgrounds = [ExportBackgroundKind.Canvas, ExportBackgroundKind.White, ExportBackgroundKind.Transparent, ExportBackgroundKind.Custom];

    public double MinPadding => ExportCommonOptions.MinPadding;

    public double MaxPadding => ExportCommonOptions.MaxPadding;

    public bool IsSelectionAvailable => hasSelection;

    public int ScopeIndex
    {
        get => Array.IndexOf(scopes, options.Common.Scope);
        set => Choose(scopes, value, options.Common.Scope, scope => UpdateCommon(common => common with { Scope = scope }));
    }

    public int ThemeIndex
    {
        get => Array.IndexOf(themes, options.Common.Theme);
        set => Choose(themes, value, options.Common.Theme, theme => UpdateCommon(common => common with { Theme = theme }));
    }

    public int BackgroundIndex
    {
        get => Array.IndexOf(backgrounds, options.Common.Background.Kind);
        set => Choose(backgrounds, value, options.Common.Background.Kind, kind => UpdateCommon(common => common with { Background = common.Background with { Kind = kind } }));
    }

    public bool IsCustomBackground => options.Common.Background.Kind == ExportBackgroundKind.Custom;

    public Color CustomColor
    {
        get
        {
            var rgb = options.Common.Background.CustomColor;
            return Color.FromArgb(byte.MaxValue, rgb.R, rgb.G, rgb.B);
        }

        set
        {
            var rgb = new PaletteRgb(value.R, value.G, value.B);
            if (rgb != options.Common.Background.CustomColor)
            {
                UpdateCommon(common => common with { Background = ExportBackground.Custom(rgb) });
            }
        }
    }

    public double Padding
    {
        get => options.Common.Padding;
        set => ChangeNumber(value, options.Common.Padding, padding => UpdateCommon(common => common with { Padding = padding }));
    }

    public bool IncludeDots
    {
        get => options.Common.IncludeDots;
        set
        {
            if (value != options.Common.IncludeDots)
            {
                UpdateCommon(common => common with { IncludeDots = value });
            }
        }
    }

    // Controls report -1 while their items are rebuilt, and echo values the view model just pushed; neither is a new choice.
    private static void Choose<T>(T[] values, int index, T current, Action<T> apply)
        where T : struct, Enum
    {
        if (index >= 0 && index < values.Length && !EqualityComparer<T>.Default.Equals(values[index], current))
        {
            apply(values[index]);
        }
    }

    // A cleared NumberBox reports NaN; the old value then stays and the box shows it again.
    private static void ChangeNumber(double value, double current, Action<double> apply)
    {
        if (double.IsFinite(value) && value != current)
        {
            apply(value);
        }
    }

    private void UpdateCommon(Func<ExportCommonOptions, ExportCommonOptions> change) => Update(options with { Common = change(options.Common) });
}
