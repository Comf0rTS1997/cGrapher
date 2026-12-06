namespace CGrapher.Core.Interaction;

/// <summary>What a context request landed on; Canvas means empty space.</summary>
public enum CanvasContextTarget
{
    Canvas,
    Node,
    Wire,
    Section,
}
