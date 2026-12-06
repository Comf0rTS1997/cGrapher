namespace CGrapher.App.Shell;

/// <summary>Captured pixels in BGRA8 premultiplied order.</summary>
internal sealed record ShellSnapshotImage(byte[] Pixels, int Width, int Height);
