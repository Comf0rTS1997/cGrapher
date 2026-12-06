namespace CGrapher.Pdf;

/// <summary>Resource names of one content stream: each font, XObject and graphics state object gets one short name, in order of first use.</summary>
internal sealed class PdfResources
{
    private const string FontPrefix = "F";
    private const string ImagePrefix = "Im";
    private const string FormPrefix = "Fm";
    private const string StatePrefix = "GS";

    private readonly Category fonts = new(PdfNames.Font);
    private readonly Category xobjects = new(PdfNames.XObject);
    private readonly Category states = new(PdfNames.ExtGState);
    private int imageCount;
    private int formCount;

    public string Font(PdfReference font) => fonts.NameOf(font, () => FontPrefix + (fonts.Count + 1));

    public string Image(PdfReference image) => xobjects.NameOf(image, () => ImagePrefix + ++imageCount);

    public string Form(PdfReference form) => xobjects.NameOf(form, () => FormPrefix + ++formCount);

    public string State(PdfReference state) => states.NameOf(state, () => StatePrefix + (states.Count + 1));

    /// <summary>The resource dictionary, with only the categories in use.</summary>
    public PdfDictionary ToDictionary()
    {
        var dictionary = new PdfDictionary();
        foreach (var category in new[] { fonts, xobjects, states })
        {
            if (category.Count > 0)
            {
                dictionary.Add(category.Key, category.ToDictionary());
            }
        }

        return dictionary;
    }

    private sealed class Category(string key)
    {
        private readonly Dictionary<int, string> names = [];
        private readonly List<(string Name, PdfReference Reference)> ordered = [];

        public string Key { get; } = key;

        public int Count => ordered.Count;

        public string NameOf(PdfReference reference, Func<string> newName)
        {
            if (names.TryGetValue(reference.Number, out var name))
            {
                return name;
            }

            name = newName();
            names.Add(reference.Number, name);
            ordered.Add((name, reference));
            return name;
        }

        public PdfDictionary ToDictionary()
        {
            var dictionary = new PdfDictionary();
            foreach (var (name, reference) in ordered)
            {
                dictionary.Add(name, reference);
            }

            return dictionary;
        }
    }
}
