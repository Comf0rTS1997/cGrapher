using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace CGrapher.App.Shell;

/// <summary>Window-level shortcuts for the file, app and edit commands; every other key belongs to the canvas.</summary>
public sealed partial class ShellKeyboardShortcuts
{
    // VK_OEM_COMMA has no named VirtualKey member.
    private const VirtualKey CommaKey = (VirtualKey)0xBC;

    private readonly ShellViewModel viewModel;

    public ShellKeyboardShortcuts(ShellViewModel viewModel)
    {
        this.viewModel = viewModel;
    }

    private enum ShortcutScope
    {
        /// <summary>Works wherever focus is in the window content, text boxes included.</summary>
        Application,

        /// <summary>Acts on the diagram selection, so it stays out of the way of text editing.</summary>
        Editing,
    }

    /// <summary>Adds the shortcuts to the window content root.</summary>
    public void Attach(UIElement root)
    {
        // Command buttons carry their own tooltips; the root must not grow an automatic accelerator tooltip.
        root.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
        foreach (var shortcut in CreateShortcuts())
        {
            var accelerator = new KeyboardAccelerator { Key = shortcut.Key, Modifiers = shortcut.Modifiers };
            accelerator.Invoked += (_, args) => OnInvoked(root, shortcut, args);
            root.KeyboardAccelerators.Add(accelerator);
        }
    }

    private static void OnInvoked(UIElement root, Shortcut shortcut, KeyboardAcceleratorInvokedEventArgs args)
    {
        // An unhandled accelerator leaves the key to whoever owns focus.
        if (!IsAvailable(root, shortcut.Scope))
        {
            return;
        }

        args.Handled = true;
        if (shortcut.Command.CanExecute(null))
        {
            shortcut.Command.Execute(null);
        }
    }

    // Root accelerators also fire for keys a text box left unhandled (Ctrl+D) and for focus in popups, so check focus.
    private static bool IsAvailable(UIElement root, ShortcutScope scope)
    {
        if (FocusManager.GetFocusedElement(root.XamlRoot) is not DependencyObject focused)
        {
            return true;
        }

        // Focus inside a dialog, menu or other popup is outside the root.
        if (!IsWithin(focused, root))
        {
            return false;
        }

        return scope == ShortcutScope.Application || !IsTextInput(focused);
    }

    private static bool IsWithin(DependencyObject element, UIElement root)
    {
        for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return false;
    }

    // NumberBox and AutoSuggestBox focus their inner TextBox.
    private static bool IsTextInput(DependencyObject element)
    {
        return element is TextBox or RichEditBox or PasswordBox;
    }

    private Shortcut[] CreateShortcuts()
    {
        const VirtualKeyModifiers ctrl = VirtualKeyModifiers.Control;
        const VirtualKeyModifiers ctrlShift = VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift;
        return
        [
            new(VirtualKey.N, ctrl, viewModel.NewCommand, ShortcutScope.Application),
            new(VirtualKey.O, ctrl, viewModel.OpenCommand, ShortcutScope.Application),
            new(VirtualKey.S, ctrl, viewModel.SaveCommand, ShortcutScope.Application),
            new(VirtualKey.S, ctrlShift, viewModel.SaveAsCommand, ShortcutScope.Application),
            new(VirtualKey.E, ctrl, viewModel.ExportCommand, ShortcutScope.Application),
            new(CommaKey, ctrl, viewModel.SettingsCommand, ShortcutScope.Application),
            new(VirtualKey.Z, ctrl, viewModel.UndoCommand, ShortcutScope.Editing),
            new(VirtualKey.Y, ctrl, viewModel.RedoCommand, ShortcutScope.Editing),
            new(VirtualKey.Z, ctrlShift, viewModel.RedoCommand, ShortcutScope.Editing),
            new(VirtualKey.X, ctrl, viewModel.CutCommand, ShortcutScope.Editing),
            new(VirtualKey.C, ctrl, viewModel.CopyCommand, ShortcutScope.Editing),
            new(VirtualKey.V, ctrl, viewModel.PasteCommand, ShortcutScope.Editing),
            new(VirtualKey.D, ctrl, viewModel.DuplicateCommand, ShortcutScope.Editing),
            new(VirtualKey.Delete, VirtualKeyModifiers.None, viewModel.DeleteCommand, ShortcutScope.Editing),
        ];
    }

    private sealed record Shortcut(VirtualKey Key, VirtualKeyModifiers Modifiers, ICommand Command, ShortcutScope Scope);
}
