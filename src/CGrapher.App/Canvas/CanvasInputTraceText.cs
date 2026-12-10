using Microsoft.UI.Xaml;

namespace CGrapher.App.Canvas;

/// <summary>Area names and element descriptions for the canvas input trace; elements are named by type and x:Name only, never by their text.</summary>
internal static class CanvasInputTraceText
{
    public const string PointerArea = "pointer";
    public const string DoubleClickArea = "double-click";
    public const string EditorArea = "editor";
    public const string FocusArea = "focus";
    public const string KeyArea = "key";

    private const string NoElement = "none";
    private const string NameSeparator = "#";

    public static string Describe(object? element) => element switch
    {
        null => NoElement,
        FrameworkElement { Name.Length: > 0 } named => named.GetType().Name + NameSeparator + named.Name,
        _ => element.GetType().Name,
    };
}
