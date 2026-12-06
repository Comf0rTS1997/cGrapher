namespace CGrapher.Core.Interaction;

/// <summary>Kind of device behind a pointer event; fingers land less precisely, so touch gets wider tolerances.</summary>
public enum CanvasPointerDevice
{
    Mouse,
    Pen,
    Touch,
}
