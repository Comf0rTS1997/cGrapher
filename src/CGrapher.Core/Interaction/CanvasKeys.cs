namespace CGrapher.Core.Interaction;

/// <summary>Key code helpers for the canvas.</summary>
public static class CanvasKeys
{
    /// <summary>Canvas key for a Windows virtual-key code, or <see cref="CanvasKey.None"/> when the canvas ignores the key.</summary>
    public static CanvasKey FromVirtualKey(int virtualKey)
    {
        var key = (CanvasKey)virtualKey;
        return Enum.IsDefined(key) ? key : CanvasKey.None;
    }

    internal static bool IsLetter(CanvasKey key) => key is >= CanvasKey.A and <= CanvasKey.Z;

    /// <summary>Upper-case letter of a letter key, used to look up tool shortcuts.</summary>
    internal static char Letter(CanvasKey key) => (char)key;
}
