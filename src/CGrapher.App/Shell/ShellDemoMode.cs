using CGrapher.App.Common;
using CGrapher.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CGrapher.App.Shell;

/// <summary>Demo mode: the diagram fills the screen read-only, without window chrome, until the user leaves it.</summary>
public sealed partial class ShellDemoMode : ObservableObject
{
    private readonly CanvasViewState viewState;
    private readonly PendingEditCoordinator pendingEdits;

    public ShellDemoMode(CanvasViewState viewState, PendingEditCoordinator pendingEdits)
    {
        this.viewState = viewState;
        this.pendingEdits = pendingEdits;
        EnterCommand = new RelayCommand(Enter, () => !IsActive);
        ExitCommand = new RelayCommand(Exit, () => IsActive);
    }

    /// <summary>Gets whether the demo is showing; the window hides its chrome and goes full screen while it is.</summary>
    public bool IsActive
    {
        get;
        private set
        {
            if (SetProperty(ref field, value, nameof(IsActive)))
            {
                EnterCommand.NotifyCanExecuteChanged();
                ExitCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public RelayCommand EnterCommand { get; }

    public RelayCommand ExitCommand { get; }

    // Typing still open in a label or pane field is committed first, so the demo shows it and read-only finds no edit half done.
    private void Enter()
    {
        if (IsActive)
        {
            return;
        }

        pendingEdits.CommitAll();
        viewState.IsReadOnly = true;
        IsActive = true;

        // Requested once the chrome is going away, so the fit keeps following the canvas as it grows to the full screen.
        viewState.RequestFit();
    }

    // The canvas puts its camera back when read-only ends, after the chrome has been asked to return.
    private void Exit()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        viewState.IsReadOnly = false;
    }
}
