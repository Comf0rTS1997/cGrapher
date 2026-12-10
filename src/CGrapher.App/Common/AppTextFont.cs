using Microsoft.Graphics.Canvas.Text;

namespace CGrapher.App.Common;

/// <summary>The installed font family diagram text is drawn in, resolved once from the system font list.</summary>
public sealed class AppTextFont
{
    /// <summary>Family the design asks for; Windows 11 ships it.</summary>
    public const string PreferredFamily = "Segoe UI Variable Text";

    /// <summary>Family drawn instead where the preferred one is missing, as on Windows 10.</summary>
    public const string FallbackFamily = "Segoe UI";

    // Family names are compared in English so a localized font list still finds the preferred family.
    private const string FamilyNameLocale = "en-us";

    private readonly Lazy<HashSet<string>> installedFamilies = new(ReadInstalledFamilies);
    private readonly Lazy<string> familyName;

    public AppTextFont()
    {
        familyName = new Lazy<string>(ResolveInstalledFamily);
    }

    /// <summary>Gets the installed family to put in Win2D text formats.</summary>
    public string FamilyName => familyName.Value;

    /// <summary>Maps a requested family to the one to draw with: the design family and families that are not installed resolve to the app's family, others pass through.</summary>
    public string Resolve(string requestedFamily)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedFamily);
        if (string.Equals(requestedFamily, PreferredFamily, StringComparison.OrdinalIgnoreCase))
        {
            return FamilyName;
        }

        return installedFamilies.Value.Contains(requestedFamily) ? requestedFamily : FamilyName;
    }

    // A file from another machine may name a family this one lacks; drawing it in the app's family keeps the canvas and every export alike.
    private static HashSet<string> ReadInstalledFamilies()
    {
        var families = new HashSet<string>(CanvasTextFormat.GetSystemFontFamilies(new[] { FamilyNameLocale }), StringComparer.OrdinalIgnoreCase);
        families.UnionWith(CanvasTextFormat.GetSystemFontFamilies());
        return families;
    }

    private string ResolveInstalledFamily() => installedFamilies.Value.Contains(PreferredFamily) ? PreferredFamily : FallbackFamily;
}
