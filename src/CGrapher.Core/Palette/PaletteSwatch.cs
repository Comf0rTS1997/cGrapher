namespace CGrapher.Core.Palette;

/// <summary>Resolved fill and stroke pair for one colour in one theme.</summary>
public readonly record struct PaletteSwatch(PaletteRgb Fill, PaletteRgb Stroke);
