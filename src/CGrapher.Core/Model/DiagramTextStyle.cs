namespace CGrapher.Core.Model;

/// <summary>Text formatting of a node or wire label; a null text colour means automatic.</summary>
public readonly record struct DiagramTextStyle(bool Bold, bool Italic, bool Underline, DiagramColor? TextColor)
{
    public static DiagramTextStyle Plain => default;

    public static DiagramTextStyle BoldOnly => new(true, false, false, null);
}
