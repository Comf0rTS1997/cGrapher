using CGrapher.Core.Model;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Export;

/// <summary>Input of one scene build; AppTheme resolves the FollowApp theme.</summary>
public sealed record ExportSceneRequest(DiagramDocument Document, IReadOnlySet<string> SelectedIds, ExportOptions Options, PaletteTheme AppTheme);
