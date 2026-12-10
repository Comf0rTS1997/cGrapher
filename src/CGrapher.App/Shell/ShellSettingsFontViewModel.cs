using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Shell;

/// <summary>Default font family and size in the Settings dialog; changes apply to the shared EditorSettings immediately.</summary>
public sealed class ShellSettingsFontViewModel : ObservableObject
{
    private readonly EditorSettings settings;
    private readonly AppFontCatalog catalog;

    public ShellSettingsFontViewModel(EditorSettings settings, AppFontCatalog catalog)
    {
        this.settings = settings;
        this.catalog = catalog;
        settings.PropertyChanged += OnSettingsChanged;
    }

    public double MinFontSize => EditorSettings.MinFontSize;

    public double MaxFontSize => EditorSettings.MaxFontSize;

    public IReadOnlyList<string> FamilyOptions => catalog.Families;

    /// <summary>Gets or sets the default family as an index in <see cref="FamilyOptions"/>; -1 while the saved family is not listed.</summary>
    public int FamilyIndex
    {
        get => catalog.IndexOf(settings.DefaultFontFamily);
        set
        {
            // The picker reports -1 while its items are rebuilt, which is not a choice.
            if (value >= 0 && value < catalog.Families.Count)
            {
                settings.DefaultFontFamily = catalog.Families[value];
            }
        }
    }

    /// <summary>Gets the saved family, which the picker shows when it has no entry for it.</summary>
    public string FamilyPlaceholder => settings.DefaultFontFamily;

    public double FontSize
    {
        get => settings.DefaultFontSize;
        set
        {
            if (double.IsFinite(value))
            {
                settings.DefaultFontSize = value;
                return;
            }

            // A cleared box reports NaN; the saved size stays and the box shows it again.
            OnPropertyChanged(nameof(FontSize));
        }
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(EditorSettings.DefaultFontFamily):
                OnPropertyChanged(nameof(FamilyIndex));
                OnPropertyChanged(nameof(FamilyPlaceholder));
                break;
            case nameof(EditorSettings.DefaultFontSize):
                OnPropertyChanged(nameof(FontSize));
                break;
        }
    }
}
