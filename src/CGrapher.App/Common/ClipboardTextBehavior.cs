using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace CGrapher.App.Common;

/// <summary>Attached behaviour that keeps text copied or cut from a TextBox out of clipboard history and cloud clipboard sync.</summary>
public static class ClipboardTextBehavior
{
    public static readonly DependencyProperty IsLocalOnlyProperty = DependencyProperty.RegisterAttached(
        "IsLocalOnly",
        typeof(bool),
        typeof(ClipboardTextBehavior),
        new PropertyMetadata(false, OnIsLocalOnlyChanged));

    private const string LogPrefix = "[cGrapher] Clipboard:";

    private static readonly ClipboardContentOptions localOnlyOptions = new()
    {
        IsRoamable = false,
        IsAllowedInHistory = false,
    };

    public static bool GetIsLocalOnly(TextBox textBox)
    {
        ArgumentNullException.ThrowIfNull(textBox);
        return (bool)textBox.GetValue(IsLocalOnlyProperty);
    }

    public static void SetIsLocalOnly(TextBox textBox, bool value)
    {
        ArgumentNullException.ThrowIfNull(textBox);
        textBox.SetValue(IsLocalOnlyProperty, value);
    }

    private static void OnIsLocalOnlyChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not TextBox textBox)
        {
            throw new InvalidOperationException($"{nameof(ClipboardTextBehavior)}.IsLocalOnly only applies to a TextBox.");
        }

        textBox.CopyingToClipboard -= OnCopyingToClipboard;
        textBox.CuttingToClipboard -= OnCuttingToClipboard;
        if (args.NewValue is true)
        {
            textBox.CopyingToClipboard += OnCopyingToClipboard;
            textBox.CuttingToClipboard += OnCuttingToClipboard;
        }
    }

    private static void OnCopyingToClipboard(TextBox sender, TextControlCopyingToClipboardEventArgs args)
    {
        if (sender.SelectionLength == 0)
        {
            return;
        }

        // Handled even when the clipboard refuses, so the text never falls back to the default, roaming copy.
        args.Handled = true;
        TrySetText(sender.SelectedText, DataPackageOperation.Copy);
    }

    private static void OnCuttingToClipboard(TextBox sender, TextControlCuttingToClipboardEventArgs args)
    {
        if (sender.SelectionLength == 0)
        {
            return;
        }

        args.Handled = true;
        if (TrySetText(sender.SelectedText, DataPackageOperation.Move))
        {
            sender.SelectedText = string.Empty;
        }
    }

    private static bool TrySetText(string text, DataPackageOperation operation)
    {
        var package = new DataPackage { RequestedOperation = operation };
        package.SetText(text);
        try
        {
            if (!Clipboard.SetContentWithOptions(package, localOnlyOptions))
            {
                Log("Windows did not accept the copied text.");
                return false;
            }

            // Flushing keeps the text available after the app exits, as a normal TextBox copy does.
            Clipboard.Flush();
            return true;
        }
        catch (COMException exception)
        {
            // Another process can hold the clipboard open; the copy is dropped rather than retried.
            Log($"The clipboard is busy. {exception.Message}");
            return false;
        }
    }

    private static void Log(string message)
    {
        Trace.WriteLine($"{LogPrefix} {message}");
    }
}
