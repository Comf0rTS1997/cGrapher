using System.Windows.Input;
using CGrapher.App.Canvas;
using CGrapher.App.Common;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace CGrapher.App.Shell;

/// <summary>Window-level shortcuts for the file, app, edit and demo commands; every other key belongs to the canvas.</summary>
public sealed partial class ShellKeyboardShortcuts
{
    // VK_OEM_COMMA has no named VirtualKey member.
    private const VirtualKey CommaKey = (VirtualKey)0xBC;
    private const string TraceArea = "shortcut";

    private readonly ShellViewModel viewModel;
    private readonly AppInputTrace trace;

    public ShellKeyboardShortcuts(ShellViewModel viewModel, AppInputTrace trace)
    {
        this.viewModel = viewModel;
        this.trace = trace;
    }

    private enum ShortcutScope
    {
        /// <summary>Works wherever focus is in the window content, text boxes included.</summary>
        Application,

        /// <summary>Acts on the diagram selection, so it stays out of the way of text editing.</summary>
        Editing,

        /// <summary>Works only in demo mode, wherever focus is; demo mode turns every other shortcut off.</summary>
        Demo,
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

    private void OnInvoked(UIElement root, Shortcut shortcut, KeyboardAcceleratorInvokedEventArgs args)
    {
        var focused = FocusManager.GetFocusedElement(root.XamlRoot);
        var available = IsAvailable(focused as DependencyObject, root.XamlRoot, shortcut.Scope);
        var canExecute = available && shortcut.Command.CanExecute(null);
        trace.Write(TraceArea, $"{shortcut.Modifiers}+{shortcut.Key} focus={CanvasInputTraceText.Describe(focused)} available={available} canExecute={canExecute}");

        // An unhandled accelerator leaves the key to whoever owns focus.
        if (!available)
        {
            return;
        }

        args.Handled = true;
        if (canExecute)
        {
            shortcut.Command.Execute(null);
        }
    }

    // Root accelerators also fire for keys a text box left unhandled (Ctrl+D) and for focus in popups, so check focus.
    private bool IsAvailable(DependencyObject? focused, XamlRoot xamlRoot, ShortcutScope scope)
    {
        // Demo mode turns off every shortcut but its exit key, which outside demo mode leaves Escape to the canvas.
        if ((scope == ShortcutScope.Demo) != viewModel.IsDemoActive)
        {
            return false;
        }

        if (focused is null)
        {
            return true;
        }

        // Only popup focus is outside the window: focus parked above the content, as on the root scroll viewer after its element closed, still counts.
        if (IsInOpenPopup(focused, xamlRoot))
        {
            return false;
        }

        return scope != ShortcutScope.Editing || !IsTextInput(focused);
    }

    // Dialogs, menus and flyouts all show their content in a popup.
    private static bool IsInOpenPopup(DependencyObject element, XamlRoot xamlRoot)
    {
        foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(xamlRoot))
        {
            if (popup.Child is { } child && IsWithin(element, child))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWithin(DependencyObject element, UIElement ancestor)
    {
        for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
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
            new(VirtualKey.F5, VirtualKeyModifiers.None, viewModel.DemoCommand, ShortcutScope.Application),
            new(VirtualKey.Escape, VirtualKeyModifiers.None, viewModel.ExitDemoCommand, ShortcutScope.Demo),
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
