using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.Core.Editing;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Properties;

/// <summary>Font family picker and size box of the selected text targets; each committed choice is one undo step.</summary>
public sealed partial class PropertiesFontViewModel : ObservableObject
{
    private const int NoSelection = -1;
    private const int DefaultFamilyIndex = 0;

    // The Default entry comes first, so each listed family sits one place later than in the catalog.
    private const int FamilyIndexOffset = 1;

    private readonly DiagramEditor editor;
    private readonly EditorSettings settings;
    private readonly AppFontCatalog catalog;
    private readonly PropertiesFontText text;
    private DiagramTextFontSummary? summary;
    private DiagramTextRole? sharedRole;
    private bool isLoading;

    public PropertiesFontViewModel(DiagramEditor editor, EditorSettings settings, AppFontCatalog catalog, PropertiesFontText text)
    {
        this.editor = editor;
        this.settings = settings;
        this.catalog = catalog;
        this.text = text;
        FamilyOptions = BuildFamilyOptions();
        FamilyIndex = NoSelection;
        FamilyPlaceholder = string.Empty;
        FontSize = double.NaN;
        SizePlaceholder = string.Empty;
        settings.PropertyChanged += OnSettingsChanged;
    }

    public double MinFontSize => DiagramTextStyle.MinFontSize;

    public double MaxFontSize => DiagramTextStyle.MaxFontSize;

    /// <summary>Gets the family entries: "Default (family)" first, then every listed family.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> FamilyOptions { get; private set; }

    /// <summary>Gets or sets the chosen entry in <see cref="FamilyOptions"/>; -1 while the families differ or are not listed.</summary>
    [ObservableProperty]
    public partial int FamilyIndex { get; set; }

    /// <summary>Gets what the picker shows without a chosen entry: "Mixed" or the unlisted family's name.</summary>
    [ObservableProperty]
    public partial string FamilyPlaceholder { get; private set; }

    /// <summary>Gets or sets the explicit size the targets share; NaN while they follow the default or differ.</summary>
    [ObservableProperty]
    public partial double FontSize { get; set; }

    /// <summary>Gets what the empty size box shows: the default size or "Mixed".</summary>
    [ObservableProperty]
    public partial string SizePlaceholder { get; private set; }

    /// <summary>Shows the targets' font; sharedRole is the text role every target has, or null when the roles differ.</summary>
    public void Load(IReadOnlyList<DiagramTextStyle> styles, DiagramTextRole? sharedRole)
    {
        summary = DiagramTextFontSummary.Of(styles);
        this.sharedRole = sharedRole;
        ShowFamily();
        ShowSize();
    }

    partial void OnFamilyIndexChanged(int value)
    {
        // The picker reports -1 while its items are replaced, which is not a choice.
        if (isLoading || summary is not { } current || value < 0 || value >= FamilyOptions.Count)
        {
            return;
        }

        var family = value == DefaultFamilyIndex ? null : catalog.Families[value - FamilyIndexOffset];
        if (current.IsFamilyUniform && string.Equals(family, current.FontFamily, StringComparison.Ordinal))
        {
            return;
        }

        editor.SetFontFamily(family);
    }

    partial void OnFontSizeChanged(double value)
    {
        if (isLoading || summary is not { } current)
        {
            return;
        }

        // A cleared box reads as NaN and returns the targets to the default size.
        double? size = double.IsFinite(value) ? DiagramTextStyle.ClampFontSize(value) : null;
        if (current.IsSizeUniform && current.FontSize == size)
        {
            return;
        }

        editor.SetFontSize(size);
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(EditorSettings.DefaultFontFamily):
                ReplaceFamilyOptions();
                break;
            case nameof(EditorSettings.DefaultFontSize):
                ShowSize();
                break;
        }
    }

    // New items clear the picker's selection, so the shown entry is pushed to it again afterwards.
    private void ReplaceFamilyOptions()
    {
        isLoading = true;
        try
        {
            FamilyOptions = BuildFamilyOptions();
        }
        finally
        {
            isLoading = false;
        }

        ShowFamily();
        OnPropertyChanged(nameof(FamilyIndex));
    }

    private string[] BuildFamilyOptions() => [text.DefaultFamily(settings.DefaultFontFamily), .. catalog.Families];

    private void ShowFamily()
    {
        if (summary is not { } current)
        {
            return;
        }

        var (index, placeholder) = FamilyStateOf(current);
        isLoading = true;
        try
        {
            FamilyIndex = index;
        }
        finally
        {
            isLoading = false;
        }

        FamilyPlaceholder = placeholder;
    }

    private (int Index, string Placeholder) FamilyStateOf(DiagramTextFontSummary current)
    {
        if (!current.IsFamilyUniform)
        {
            return (NoSelection, text.Mixed);
        }

        if (current.FontFamily is not { } family)
        {
            return (DefaultFamilyIndex, string.Empty);
        }

        var listed = catalog.IndexOf(family);
        return listed == AppFontCatalog.NotListed ? (NoSelection, family) : (listed + FamilyIndexOffset, string.Empty);
    }

    private void ShowSize()
    {
        if (summary is not { } current)
        {
            return;
        }

        isLoading = true;
        try
        {
            FontSize = current.FontSize ?? double.NaN;
        }
        finally
        {
            isLoading = false;
        }

        SizePlaceholder = SizePlaceholderOf(current);
    }

    private string SizePlaceholderOf(DiagramTextFontSummary current)
    {
        if (!current.IsSizeUniform)
        {
            return text.Mixed;
        }

        return sharedRole is { } role ? text.DefaultSize(settings.TextMetrics.DefaultSizeOf(role)) : text.Default;
    }
}
