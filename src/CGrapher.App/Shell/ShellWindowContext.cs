using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace CGrapher.App.Shell;

/// <summary>Hands the main window to shell services once it exists, so they need not depend on MainWindow itself.</summary>
public sealed partial class ShellWindowContext
{
    private Window? window;

    /// <summary>Gets the attached main window.</summary>
    public Window Window => window ?? throw new InvalidOperationException("The main window has not been attached yet.");

    public AppWindow AppWindow => Window.AppWindow;

    /// <summary>Gets the window's root content element.</summary>
    public FrameworkElement Root => Window.Content as FrameworkElement
        ?? throw new InvalidOperationException("The main window content must be a FrameworkElement.");

    /// <summary>Gets the XAML root for dialogs; only available once the window content is loaded.</summary>
    public XamlRoot XamlRoot => Root.XamlRoot
        ?? throw new InvalidOperationException("The main window content is not loaded yet.");

    public void Attach(Window mainWindow)
    {
        if (window is not null)
        {
            throw new InvalidOperationException("A main window is already attached.");
        }

        window = mainWindow;
    }
}
