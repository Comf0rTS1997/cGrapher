using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Shell;

/// <summary>Icon-only command bar: app menu, undo/redo, clipboard commands, demo mode and the properties pane toggle.</summary>
public sealed partial class ShellCommandBar : UserControl
{
    public ShellCommandBar(ShellViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ShellViewModel ViewModel { get; }

    /// <summary>Opens the app menu; completes once it is shown, for snapshot captures.</summary>
    public Task OpenAppMenuAsync()
    {
        var opened = new TaskCompletionSource();

        void OnOpened(object? sender, object args)
        {
            AppMenu.Opened -= OnOpened;
            opened.TrySetResult();
        }

        // Snapshots can only capture in-window popups, which lack the system acrylic of the normal windowed menu.
        AppMenu.ShouldConstrainToRootBounds = true;
        AppMenu.Opened += OnOpened;
        AppMenu.ShowAt(AppMenuButton);
        return opened.Task;
    }
}
