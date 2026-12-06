namespace CGrapher.Core.Model;

/// <summary>Display name and default size of a node kind.</summary>
public sealed record DiagramNodeKindInfo(DiagramNodeKind Kind, string DisplayName, double DefaultWidth, double DefaultHeight);
