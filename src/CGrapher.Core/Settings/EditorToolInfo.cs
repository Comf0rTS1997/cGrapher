using CGrapher.Core.Model;

namespace CGrapher.Core.Settings;

/// <summary>Display name, single-key shortcut and drawn node kind (if any) of a tool.</summary>
public sealed record EditorToolInfo(EditorTool Tool, string DisplayName, char ShortcutKey, DiagramNodeKind? NodeKind);
