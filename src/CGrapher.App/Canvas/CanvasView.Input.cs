using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;

namespace CGrapher.App.Canvas;

public sealed partial class CanvasView
{
    // Only the pointer that started the running gesture drives it; a second touch or a mouse press elsewhere must not.
    private uint? gesturePointerId;

    // Set while the interaction handles a release, which can open the label editor, for example after drawing a shape.
    private bool releasingPointer;

    private static CanvasModifiers CurrentModifiers() =>
        (IsKeyDown(VirtualKey.Shift) ? CanvasModifiers.Shift : CanvasModifiers.None)
        | (IsKeyDown(VirtualKey.Control) ? CanvasModifiers.Control : CanvasModifiers.None)
        | (IsKeyDown(VirtualKey.Menu) ? CanvasModifiers.Alt : CanvasModifiers.None);

    private static bool IsKeyDown(VirtualKey key) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private static CanvasModifiers ModifiersOf(VirtualKeyModifiers modifiers) =>
        (modifiers.HasFlag(VirtualKeyModifiers.Shift) ? CanvasModifiers.Shift : CanvasModifiers.None)
        | (modifiers.HasFlag(VirtualKeyModifiers.Control) ? CanvasModifiers.Control : CanvasModifiers.None)
        | (modifiers.HasFlag(VirtualKeyModifiers.Menu) ? CanvasModifiers.Alt : CanvasModifiers.None);

    private static GeoPoint ToGeoPoint(Point point) => new(point.X, point.Y);

    // Pen and touch contacts act as the left button.
    private static CanvasPointerButton ButtonOf(PointerPoint point)
    {
        if (point.PointerDeviceType != PointerDeviceType.Mouse)
        {
            return CanvasPointerButton.Left;
        }

        return point.Properties.PointerUpdateKind switch
        {
            PointerUpdateKind.MiddleButtonPressed => CanvasPointerButton.Middle,
            PointerUpdateKind.RightButtonPressed => CanvasPointerButton.Right,
            _ => CanvasPointerButton.Left,
        };
    }

    private static CanvasPointerDevice DeviceOf(PointerPoint point) => point.PointerDeviceType switch
    {
        PointerDeviceType.Touch => CanvasPointerDevice.Touch,
        PointerDeviceType.Pen => CanvasPointerDevice.Pen,
        _ => CanvasPointerDevice.Mouse,
    };

    private CanvasPointerInput InputOf(PointerRoutedEventArgs args, out PointerPoint point)
    {
        point = args.GetCurrentPoint(SurfaceHost);
        return new CanvasPointerInput(ToGeoPoint(point.Position), ModifiersOf(args.KeyModifiers), CanvasPointerTime.ToMilliseconds(point.Timestamp))
        {
            Device = DeviceOf(point),
        };
    }

    private void OnSurfacePointerPressed(object sender, PointerRoutedEventArgs args)
    {
        if (interaction is null)
        {
            return;
        }

        var input = InputOf(args, out var point);
        TracePointer(TracePressed, point, input);
        if (TryBeginPinch(args.Pointer, point, input.Position) || gesturePointerId is not null || pinch.IsPinching)
        {
            TracePointerIgnored(TracePressed, point.PointerId);
            return;
        }

        gesturePointerId = point.PointerId;
        SurfaceHost.CapturePointer(args.Pointer);
        interaction.PointerPressed(ButtonOf(point), input);
    }

    private void OnSurfacePointerMoved(object sender, PointerRoutedEventArgs args)
    {
        if (interaction is null)
        {
            return;
        }

        var input = InputOf(args, out var point);
        if (pinch.Move(point.PointerId, input.Position) is { } step)
        {
            ApplyPinch(step);
            return;
        }

        if (!IsSecondary(point.PointerId))
        {
            TraceHeldPointerMove(point, input);
            interaction.PointerMoved(input);
        }
    }

    private void OnSurfacePointerReleased(object sender, PointerRoutedEventArgs args)
    {
        if (interaction is null)
        {
            return;
        }

        var input = InputOf(args, out var point);
        TracePointer(TraceReleased, point, input);
        pinch.Remove(point.PointerId);
        if (gesturePointerId == point.PointerId)
        {
            gesturePointerId = null;
            ReleaseGesture(input);
        }

        SurfaceHost.ReleasePointerCapture(args.Pointer);
        FocusPendingLabelEditor();
    }

    private void ReleaseGesture(CanvasPointerInput input)
    {
        releasingPointer = true;
        try
        {
            interaction?.PointerReleased(input);
        }
        finally
        {
            releasingPointer = false;
        }
    }

    // Capture loss also follows every normal release, by which time the gesture pointer was already let go.
    private void OnSurfacePointerCanceled(object sender, PointerRoutedEventArgs args)
    {
        var pointerId = args.Pointer.PointerId;
        pinch.Remove(pointerId);
        if (gesturePointerId != pointerId)
        {
            return;
        }

        TracePointerCanceled(pointerId);
        gesturePointerId = null;
        interaction?.PointerCanceled();
        FocusPendingLabelEditor();
    }

    private void OnSurfacePointerExited(object sender, PointerRoutedEventArgs args)
    {
        if (!IsSecondary(args.Pointer.PointerId))
        {
            interaction?.PointerExited();
        }
    }

    // Without a running gesture every hovering pointer counts, except fingers left over from a pinch.
    private bool IsSecondary(uint pointerId) =>
        gesturePointerId is { } active ? active != pointerId : pinch.IsPinching || pinch.Tracks(pointerId);

    private void OnSurfacePointerWheelChanged(object sender, PointerRoutedEventArgs args)
    {
        if (interaction is null)
        {
            return;
        }

        var point = args.GetCurrentPoint(SurfaceHost);
        var properties = point.Properties;
        var input = CanvasWheelInput.FromWheelDelta(ToGeoPoint(point.Position), properties.MouseWheelDelta, properties.IsHorizontalMouseWheel, ModifiersOf(args.KeyModifiers));
        interaction.PointerWheelChanged(input);
        args.Handled = true;
    }

    private void OnSurfaceContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        args.Handled = true;
        var point = args.TryGetPosition(SurfaceHost, out var position) ? ToGeoPoint(position) : KeyboardContextPoint();
        interaction?.ContextRequested(point);
    }

    // The menu key opens the menu of the selected shapes and wires, or of the canvas at its centre.
    private GeoPoint KeyboardContextPoint()
    {
        if (editor.SelectedIds.Count > 0 && editor.FitSelectionBounds is { } bounds)
        {
            return camera.WorldToScreen(bounds.Center);
        }

        return camera.ViewportCenter;
    }

    private void OnSurfaceKeyDown(object sender, KeyRoutedEventArgs args)
    {
        var key = CanvasKeys.FromVirtualKey((int)args.Key);
        if (interaction is null || key == CanvasKey.None)
        {
            return;
        }

        var modifiers = CurrentModifiers();
        args.Handled = interaction.KeyDown(key, modifiers);
        TraceKey(key, modifiers, args.Handled);
    }

    private void OnSurfaceKeyUp(object sender, KeyRoutedEventArgs args)
    {
        var key = CanvasKeys.FromVirtualKey((int)args.Key);
        if (interaction is null || key == CanvasKey.None)
        {
            return;
        }

        args.Handled = interaction.KeyUp(key);
    }

    private void OnSurfaceLostFocus(object sender, RoutedEventArgs args)
    {
        interaction?.FocusLost();
    }

    private void OnSurfaceSizeChanged(object sender, SizeChangedEventArgs args)
    {
        interaction?.ViewportResized(args.NewSize.Width, args.NewSize.Height);
    }
}
