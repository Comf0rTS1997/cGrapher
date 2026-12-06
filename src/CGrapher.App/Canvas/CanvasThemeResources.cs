using CGrapher.Core.Palette;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace CGrapher.App.Canvas;

/// <summary>Looks up theme resources for an explicit theme, because plain code lookups follow the application theme instead.</summary>
internal static class CanvasThemeResources
{
    private const string BackgroundKey = "CgCanvasBackgroundColor";
    private const string GridDotKey = "CgGridDotColor";
    private const string GridMajorDotKey = "CgGridMajorDotColor";
    private const string GuideKey = "CgSmartGuideColor";
    private const string AccentKey = "AccentFillColorDefaultBrush";
    private const string AccentSoftKey = "CgAccentSoftBrush";
    // Brush keys, because the HighContrast dictionaries define the brushes but not every colour behind them.
    private const string CardKey = "SolidBackgroundFillColorQuarternaryBrush";
    private const string TextPrimaryKey = "TextFillColorPrimaryBrush";
    private const string TextSecondaryKey = "TextFillColorSecondaryBrush";
    private const string TextOnAccentKey = "TextOnAccentFillColorPrimaryBrush";

    private const string HighContrastThemeKey = "HighContrast";

    private static readonly string[] lightThemeKeys = ["Light"];

    // App dictionaries name the dark theme "Dark", the WinUI dictionaries "Default".
    private static readonly string[] darkThemeKeys = ["Dark", "Default"];

    // XAML swaps in the HighContrast dictionaries while high contrast is on; keys they lack fall back to the light or dark ones.
    private static readonly string[] highContrastLightThemeKeys = [HighContrastThemeKey, .. lightThemeKeys];
    private static readonly string[] highContrastDarkThemeKeys = [HighContrastThemeKey, .. darkThemeKeys];

    public static CanvasColors ResolveColors(ElementTheme theme, bool highContrast)
    {
        var themeKeys = ThemeKeys(theme, highContrast);
        return new CanvasColors(
            theme == ElementTheme.Dark ? PaletteTheme.Dark : PaletteTheme.Light,
            FindColor(themeKeys, BackgroundKey),
            FindColor(themeKeys, GridDotKey),
            FindColor(themeKeys, GridMajorDotKey),
            FindColor(themeKeys, AccentKey),
            FindColor(themeKeys, AccentSoftKey),
            FindColor(themeKeys, GuideKey),
            FindColor(themeKeys, CardKey),
            FindColor(themeKeys, TextPrimaryKey),
            FindColor(themeKeys, TextSecondaryKey),
            FindColor(themeKeys, TextOnAccentKey));
    }

    private static string[] ThemeKeys(ElementTheme theme, bool highContrast) => (theme == ElementTheme.Dark, highContrast) switch
    {
        (true, true) => highContrastDarkThemeKeys,
        (false, true) => highContrastLightThemeKeys,
        (true, false) => darkThemeKeys,
        (false, false) => lightThemeKeys,
    };

    /// <summary>Colour of a Color or SolidColorBrush resource, brush opacity folded into the alpha.</summary>
    private static Color FindColor(IReadOnlyList<string> themeKeys, string key) => Find(themeKeys, key) switch
    {
        Color color => color,
        SolidColorBrush brush => CanvasColors.WithOpacity(brush.Color, brush.Opacity),
        var other => throw new InvalidOperationException($"Theme resource '{key}' is a {other.GetType().Name}, not a colour."),
    };

    private static object Find(IReadOnlyList<string> themeKeys, string key) =>
        Find(Application.Current.Resources, themeKeys, key) ?? throw new KeyNotFoundException($"Theme resource '{key}' was not found.");

    private static object? Find(ResourceDictionary dictionary, IReadOnlyList<string> themeKeys, string key)
    {
        foreach (var themeKey in themeKeys)
        {
            if (dictionary.ThemeDictionaries.TryGetValue(themeKey, out var themed) && ((ResourceDictionary)themed).TryGetValue(key, out var value))
            {
                return value;
            }
        }

        foreach (var merged in dictionary.MergedDictionaries)
        {
            if (Find(merged, themeKeys, key) is { } value)
            {
                return value;
            }
        }

        // The system accent colours live outside the theme dictionaries, so the plain entries are searched last.
        return dictionary.TryGetValue(key, out var plain) ? plain : null;
    }
}
