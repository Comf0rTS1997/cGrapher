namespace CGrapher.App.Common;

/// <summary>Whether the window takes focus and input; snapshot runs render it without ever doing either.</summary>
public sealed record AppInputMode(bool IsInteractive);
