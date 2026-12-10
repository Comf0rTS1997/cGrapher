namespace CGrapher.Core.Model;

/// <summary>Font size, height and horizontal padding of a label chip; wire chips are in world units, section title chips in screen DIPs.</summary>
public readonly record struct DiagramTextChip(double FontSize, double Height, double PaddingX);
