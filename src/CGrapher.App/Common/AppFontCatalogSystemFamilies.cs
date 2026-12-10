using Microsoft.Graphics.Canvas.Text;

namespace CGrapher.App.Common;

/// <summary>Reads the installed font family names from DirectWrite for <see cref="AppFontCatalog"/>.</summary>
public static class AppFontCatalogSystemFamilies
{
    // English names keep a chosen family the same in every UI language, matching how AppTextFont looks families up.
    private const string FamilyNameLocale = "en-us";

    public static IEnumerable<string> Read() => CanvasTextFormat.GetSystemFontFamilies(new[] { FamilyNameLocale });
}
