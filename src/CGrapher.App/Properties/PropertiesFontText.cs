using System.Globalization;

namespace CGrapher.App.Properties;

/// <summary>Wording of the font family and size boxes: the Default entries and the placeholder of a mixed selection.</summary>
public sealed class PropertiesFontText
{
    // Scaled default sizes such as 12.857 read better rounded.
    private const int SizeDecimals = 1;

    private readonly string defaultFormat;

    public PropertiesFontText(string defaultFormat, string defaultText, string mixed)
    {
        this.defaultFormat = defaultFormat;
        Default = defaultText;
        Mixed = mixed;
    }

    /// <summary>Gets the size placeholder for targets whose default sizes differ.</summary>
    public string Default { get; }

    /// <summary>Gets the placeholder for targets whose fonts differ.</summary>
    public string Mixed { get; }

    /// <summary>The first family entry, such as "Default (Segoe UI Variable Text)".</summary>
    public string DefaultFamily(string family) => string.Format(CultureInfo.CurrentCulture, defaultFormat, family);

    /// <summary>The size placeholder, such as "Default (14)".</summary>
    public string DefaultSize(double size) =>
        string.Format(CultureInfo.CurrentCulture, defaultFormat, Math.Round(size, SizeDecimals, MidpointRounding.AwayFromZero));
}
