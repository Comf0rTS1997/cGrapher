using System.Globalization;
using Microsoft.Windows.ApplicationModel.Resources;

namespace CGrapher.App.Common;

/// <summary>User-facing text from the Strings resource table, resolved for the current UI language.</summary>
public sealed class AppStrings
{
    private const string SingularSuffix = "One";
    private const string PluralSuffix = "Other";

    private readonly ResourceLoader loader;

    public AppStrings(ResourceLoader loader)
    {
        this.loader = loader;
    }

    /// <summary>Returns the string; a missing key is a packaging bug, so it throws instead of showing nothing.</summary>
    public string Get(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        var value = loader.GetString(key);
        return string.IsNullOrEmpty(value) ? throw new KeyNotFoundException($"The string resource '{key}' does not exist.") : value;
    }

    /// <summary>Fills the string's {0}-style placeholders for the current culture.</summary>
    public string Format(string key, params object?[] args) => string.Format(CultureInfo.CurrentCulture, Get(key), args);

    /// <summary>Counts like "1 shape" or "3 shapes", from the key's One and Other forms.</summary>
    public string Plural(int count, string key) => Format(key + (count == 1 ? SingularSuffix : PluralSuffix), count);
}
