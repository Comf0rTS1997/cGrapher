using System.ComponentModel;
using CGrapher.App.Common;
using CGrapher.Core.Settings;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace CGrapher.App.Shell;

/// <summary>Applies the theme preference to the window content and keeps the caption buttons readable on it.</summary>
public sealed partial class ShellThemeService
{
    private readonly EditorSettings settings;
    private readonly ShellWindowContext context;
    private readonly HighContrastMonitor highContrast;

    public ShellThemeService(EditorSettings settings, ShellWindowContext context, HighContrastMonitor highContrast)
    {
        this.settings = settings;
        this.context = context;
        this.highContrast = highContrast;
    }

    /// <summary>Raised when the effective light or dark theme of the window content changes.</summary>
    public event EventHandler? ActualThemeChanged;

    /// <summary>Gets the effective theme of the window content.</summary>
    public ElementTheme ActualTheme => context.Root.ActualTheme;

    /// <summary>Applies the current preference, follows later changes and starts the high contrast monitor; call once the window is attached.</summary>
    public void Start()
    {
        context.Root.ActualThemeChanged += OnRootActualThemeChanged;
        settings.PropertyChanged += OnSettingsChanged;
        highContrast.Start(context.AppWindow.Id);
        ApplyRequestedTheme();
        UpdateCaptionButtons();
    }

    private static ElementTheme ToElementTheme(EditorTheme theme)
    {
        // Default inherits the application theme, which follows the operating system.
        return theme switch
        {
            EditorTheme.Light => ElementTheme.Light,
            EditorTheme.Dark => ElementTheme.Dark,
            EditorTheme.System => ElementTheme.Default,
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown theme."),
        };
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(EditorSettings.Theme))
        {
            ApplyRequestedTheme();
        }
    }

    private void OnRootActualThemeChanged(FrameworkElement sender, object args)
    {
        UpdateCaptionButtons();
        ActualThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyRequestedTheme()
    {
        context.Root.RequestedTheme = ToElementTheme(settings.Theme);
    }

    private void UpdateCaptionButtons()
    {
        context.AppWindow.TitleBar.PreferredTheme = ActualTheme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;
    }
}
