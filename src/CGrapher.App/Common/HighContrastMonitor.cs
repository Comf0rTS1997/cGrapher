using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.System;

namespace CGrapher.App.Common;

/// <summary>Whether Windows high contrast is on; code that resolves theme resources itself needs it, because only XAML follows it automatically.</summary>
public sealed class HighContrastMonitor
{
    private ThemeSettings? themeSettings;
    private DispatcherQueue? dispatcher;

    /// <summary>Raised on the UI thread after high contrast was switched on or off.</summary>
    public event EventHandler? Changed;

    public bool IsOn { get; private set; }

    /// <summary>Starts following the system setting for the window; call once, on the UI thread, when the window exists.</summary>
    public void Start(WindowId window)
    {
        if (themeSettings is not null)
        {
            throw new InvalidOperationException("The high contrast monitor is already started.");
        }

        dispatcher = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("The high contrast monitor must be started on the UI thread.");
        themeSettings = ThemeSettings.CreateForWindowId(window);
        IsOn = themeSettings.HighContrast;
        themeSettings.Changed += OnThemeSettingsChanged;
    }

    // The change may arrive off the UI thread; a queue that refuses work has shut down with the app, leaving nothing to restyle.
    private void OnThemeSettingsChanged(ThemeSettings sender, object args)
    {
        dispatcher?.TryEnqueue(ApplyChange);
    }

    private void ApplyChange()
    {
        if (themeSettings is null || themeSettings.HighContrast == IsOn)
        {
            return;
        }

        IsOn = themeSettings.HighContrast;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
