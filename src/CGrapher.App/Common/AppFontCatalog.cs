using CGrapher.Core.Model;

namespace CGrapher.App.Common;

/// <summary>Font families the font pickers offer: the installed ones, read once on first use, plus the design default family.</summary>
public sealed class AppFontCatalog
{
    /// <summary>Returned by <see cref="IndexOf"/> for a family the catalog does not list.</summary>
    public const int NotListed = -1;

    private readonly Lazy<FamilyList> list;

    public AppFontCatalog(Func<IEnumerable<string>> readInstalledFamilies)
    {
        ArgumentNullException.ThrowIfNull(readInstalledFamilies);
        list = new Lazy<FamilyList>(() => FamilyList.Of(readInstalledFamilies()));
    }

    /// <summary>Gets the family names, sorted and deduplicated ignoring case.</summary>
    public IReadOnlyList<string> Families => list.Value.Names;

    /// <summary>Position of the family in <see cref="Families"/> ignoring case, or <see cref="NotListed"/>.</summary>
    public int IndexOf(string family)
    {
        ArgumentNullException.ThrowIfNull(family);
        return list.Value.Indexes.TryGetValue(family, out var index) ? index : NotListed;
    }

    private sealed record FamilyList(string[] Names, Dictionary<string, int> Indexes)
    {
        // The design default is listed even where it is not installed, since the canvas maps it to an installed family.
        public static FamilyList Of(IEnumerable<string> installed)
        {
            var names = installed
                .Where(DiagramTextStyle.IsValidFontFamily)
                .Append(DiagramTextMetrics.DefaultFontFamily)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var indexes = new Dictionary<string, int>(names.Length, StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < names.Length; index++)
            {
                indexes.Add(names[index], index);
            }

            return new FamilyList(names, indexes);
        }
    }
}
