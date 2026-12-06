using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace CGrapher.App.Shell;

/// <summary>Gives icon-only buttons a tooltip with the command name and a shortcut key chip, plus matching automation names.</summary>
public static class ShellToolTip
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text",
        typeof(string),
        typeof(ShellToolTip),
        new PropertyMetadata(string.Empty, OnChanged));

    public static readonly DependencyProperty ShortcutProperty = DependencyProperty.RegisterAttached(
        "Shortcut",
        typeof(string),
        typeof(ShellToolTip),
        new PropertyMetadata(string.Empty, OnChanged));

    private const string KeySpacingKey = "CgShortcutKeySpacing";
    private const string KeyBorderStyleKey = "ShellShortcutKeyBorderStyle";
    private const string KeyTextStyleKey = "ShellShortcutKeyTextStyle";

    public static string GetText(FrameworkElement element)
    {
        return (string)element.GetValue(TextProperty);
    }

    public static void SetText(FrameworkElement element, string value)
    {
        element.SetValue(TextProperty, value);
    }

    public static string GetShortcut(FrameworkElement element)
    {
        return (string)element.GetValue(ShortcutProperty);
    }

    public static void SetShortcut(FrameworkElement element, string value)
    {
        element.SetValue(ShortcutProperty, value);
    }

    private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not FrameworkElement element)
        {
            throw new InvalidOperationException($"{nameof(ShellToolTip)} only applies to a FrameworkElement.");
        }

        var text = GetText(element);
        var shortcut = GetShortcut(element);
        AutomationProperties.SetName(element, text);
        AutomationProperties.SetAcceleratorKey(element, shortcut);
        ToolTipService.SetToolTip(element, CreateContent(text, shortcut));
    }

    private static UIElement CreateContent(string text, string shortcut)
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        if (string.IsNullOrEmpty(shortcut))
        {
            return label;
        }

        var resources = Application.Current.Resources;
        var key = new Border
        {
            Style = (Style)resources[KeyBorderStyleKey],
            Child = new TextBlock { Text = shortcut, Style = (Style)resources[KeyTextStyleKey] },
        };

        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = (double)resources[KeySpacingKey] };
        panel.Children.Add(label);
        panel.Children.Add(key);
        return panel;
    }
}
