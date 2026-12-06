using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace CGrapher.App.Shell;

/// <summary>Win32 handle of the snapshot window, which must never be activated or receive input from the user's keyboard or mouse.</summary>
internal sealed partial class ShellSnapshotWindow
{
    private const string User32 = "user32.dll";
    private const int ExtendedStyleIndex = -20;
    private const nint NoActivateStyle = 0x08000000;
    private const nint ToolWindowStyle = 0x00000080;
    private const nint AppWindowStyle = 0x00040000;
    private const uint NoSizeFlag = 0x0001;
    private const uint NoMoveFlag = 0x0002;
    private const uint NoZOrderFlag = 0x0004;
    private const uint NoActivateFlag = 0x0010;
    private const uint FrameChangedFlag = 0x0020;
    private const uint NoOwnerZOrderFlag = 0x0200;

    // Every position change keeps the z-order and never activates, unlike SetWindowPos without SWP_NOACTIVATE.
    private const uint KeepInactiveFlags = NoZOrderFlag | NoOwnerZOrderFlag | NoActivateFlag;

    private readonly nint handle;

    public ShellSnapshotWindow(Window window)
    {
        handle = Win32Interop.GetWindowFromWindowId(window.AppWindow.Id);
        if (handle == 0)
        {
            throw new InvalidOperationException("The snapshot window has no Win32 handle.");
        }
    }

    /// <summary>Makes the window non-activating, keeps it off the taskbar and disables it so the system delivers it no keyboard or mouse input.</summary>
    public void MakeInert()
    {
        var style = ThrowOnError(GetWindowLongPtr(handle, ExtendedStyleIndex), nameof(GetWindowLongPtr));
        var inert = (style | NoActivateStyle | ToolWindowStyle) & ~AppWindowStyle;
        ThrowOnError(SetWindowLongPtr(handle, ExtendedStyleIndex, inert), nameof(SetWindowLongPtr));
        ThrowOnFailure(SetWindowPos(handle, 0, 0, 0, 0, 0, KeepInactiveFlags | NoMoveFlag | NoSizeFlag | FrameChangedFlag), nameof(SetWindowPos));

        // Win32 SetFocus fails for a disabled window, so framework focus calls cannot activate it either.
        EnableWindow(handle, false);
    }

    public void Move(PointInt32 position)
    {
        ThrowOnFailure(SetWindowPos(handle, 0, position.X, position.Y, 0, 0, KeepInactiveFlags | NoSizeFlag), nameof(SetWindowPos));
    }

    public void Resize(SizeInt32 size)
    {
        ThrowOnFailure(SetWindowPos(handle, 0, 0, 0, size.Width, size.Height, KeepInactiveFlags | NoMoveFlag), nameof(SetWindowPos));
    }

    private static void ThrowOnFailure(bool succeeded, string function)
    {
        if (!succeeded)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"{function} failed for the snapshot window.");
        }
    }

    // The generated stubs clear the last error before each call, so a zero result without an error is a legitimate zero.
    private static nint ThrowOnError(nint result, string function)
    {
        var error = Marshal.GetLastPInvokeError();
        if (result == 0 && error != 0)
        {
            throw new Win32Exception(error, $"{function} failed for the snapshot window.");
        }

        return result;
    }

    [LibraryImport(User32, EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static partial nint GetWindowLongPtr(nint window, int index);

    [LibraryImport(User32, EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static partial nint SetWindowLongPtr(nint window, int index, nint value);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    [LibraryImport(User32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnableWindow(nint window, [MarshalAs(UnmanagedType.Bool)] bool enable);
}
