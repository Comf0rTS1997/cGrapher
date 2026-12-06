using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>PDF page size in points (top-left origin) and where the scene lands: Scale points per world unit, scene (0, 0) at the content rectangle's top-left.</summary>
public sealed record ExportPdfPageLayout(double PageWidth, double PageHeight, bool IsLandscape, double Scale, GeoRect ContentRect, bool IsClipped);
