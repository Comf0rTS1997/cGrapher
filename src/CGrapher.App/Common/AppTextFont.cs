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

    private readonly Lazy<string> familyName = new(ResolveInstalledFamily);

    /// <summary>Gets the installed family to put in Win2D text formats.</summary>
    public string FamilyName => familyName.Value;

    /// <summary>Maps a requested family to the one to draw with: the design family resolves to the installed one, others pass through.</summary>
    public string Resolve(string requestedFamily)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedFamily);
        return string.Equals(requestedFamily, PreferredFamily, StringComparison.OrdinalIgnoreCase) ? FamilyName : requestedFamily;
    }

    private static string ResolveInstalledFamily()
    {
        var installed = CanvasTextFormat.GetSystemFontFamilies(new[] { FamilyNameLocale });
        return installed.Contains(PreferredFamily, StringComparer.OrdinalIgnoreCase) ? PreferredFamily : FallbackFamily;
    }
}
