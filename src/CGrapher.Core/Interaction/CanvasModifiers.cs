namespace CGrapher.Core.Interaction;

/// <summary>Modifier keys held during an input event.</summary>
[Flags]
public enum CanvasModifiers
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
}
