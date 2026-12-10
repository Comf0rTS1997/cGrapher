using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CGrapher.App.Shell;

/// <summary>Settings dialog state; changes apply to the shared EditorSettings immediately.</summary>
public sealed partial class ShellSettingsViewModel : ObservableObject
{
    private const int NoSelection = -1;

    private static readonly (EditorTheme Value, string LabelKey)[] themes =
    [
        (EditorTheme.Light, "ShellThemeLight"),
        (EditorTheme.Dark, "ShellThemeDark"),
        (EditorTheme.System, "ShellThemeSystem"),
    ];

    private static readonly (EditorWheelMode Value, string LabelKey)[] wheelModes =
    [
        (EditorWheelMode.Pan, "ShellWheelPans"),
        (EditorWheelMode.Zoom, "ShellWheelZooms"),
    ];

    private readonly EditorSettings settings;

    public ShellSettingsViewModel(EditorSettings settings, AppStrings strings, ShellSettingsFontViewModel font)
    {
        this.settings = settings;
        Font = font;
        ThemeOptions = themes.Select(option => strings.Get(option.LabelKey)).ToArray();
        WheelModeOptions = wheelModes.Select(option => strings.Get(option.LabelKey)).ToArray();
        settings.PropertyChanged += OnSettingsChanged;
    }

    public ShellSettingsFontViewModel Font { get; }

    public IReadOnlyList<string> ThemeOptions { get; }

    public IReadOnlyList<string> WheelModeOptions { get; }

    public int ThemeIndex
    {
        get => Array.FindIndex(themes, option => option.Value == settings.Theme);
        set
        {
            if (value != NoSelection)
            {
                settings.Theme = themes[value].Value;
            }
        }
    }

    public int WheelModeIndex
    {
        get => Array.FindIndex(wheelModes, option => option.Value == settings.WheelMode);
        set
        {
            if (value != NoSelection)
            {
                settings.WheelMode = wheelModes[value].Value;
            }
        }
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(EditorSettings.Theme):
                OnPropertyChanged(nameof(ThemeIndex));
                break;
            case nameof(EditorSettings.WheelMode):
                OnPropertyChanged(nameof(WheelModeIndex));
                break;
        }
    }
}
