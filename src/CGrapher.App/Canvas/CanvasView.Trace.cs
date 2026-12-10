using System.Globalization;
using CGrapher.Core.Interaction;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace CGrapher.App.Canvas;

public sealed partial class CanvasView
{
    private const string TracePressed = "press";
    private const string TraceReleased = "release";
    private const string TraceMoved = "move";
    private const string TraceNone = "-";

    // Focus events are global, so the trace watches them only while it is on and the canvas is loaded.
    private void AttachTrace(CanvasInteraction source)
    {
        if (!trace.IsEnabled)
        {
            return;
        }

        source.DoubleClickJudged += OnDoubleClickJudged;
        FocusManager.GettingFocus += OnTraceGettingFocus;
        FocusManager.GotFocus += OnTraceGotFocus;
    }

    private void DetachTrace(CanvasInteraction source)
    {
        source.DoubleClickJudged -= OnDoubleClickJudged;
        FocusManager.GettingFocus -= OnTraceGettingFocus;
        FocusManager.GotFocus -= OnTraceGotFocus;
    }

    private void TracePointer(string action, PointerPoint point, CanvasPointerInput input)
    {
        if (!trace.IsEnabled)
        {
            return;
        }

        trace.Write(
            CanvasInputTraceText.PointerArea,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{action} id={point.PointerId} device={input.Device} update={point.Properties.PointerUpdateKind} x={input.Position.X:F1} y={input.Position.Y:F1} timestamp={point.Timestamp}us inputMs={input.TimestampMs:F1} held={HeldPointer()}"));
    }

    // Hover moves would flood the bounded file, so only moves of a held pointer are traced.
    private void TraceHeldPointerMove(PointerPoint point, CanvasPointerInput input)
    {
        if (gesturePointerId == point.PointerId)
        {
            TracePointer(TraceMoved, point, input);
        }
    }

    private void TracePointerIgnored(string action, uint pointerId)
    {
        trace.Write(CanvasInputTraceText.PointerArea, $"{action} ignored id={pointerId} held={HeldPointer()} pinching={pinch.IsPinching}");
    }

    private void TracePointerCanceled(uint pointerId)
    {
        trace.Write(CanvasInputTraceText.PointerArea, $"cancel id={pointerId}");
    }

    // Handled keys never reach the window shortcuts, so the modifiers read for the key show why a shortcut did not run.
    private void TraceKey(CanvasKey key, CanvasModifiers modifiers, bool handled)
    {
        if (trace.IsEnabled)
        {
            trace.Write(CanvasInputTraceText.KeyArea, $"down {key} modifiers={modifiers} handled={handled}");
        }
    }

    private string HeldPointer() => gesturePointerId is { } id ? id.ToString(CultureInfo.InvariantCulture) : TraceNone;

    private void OnDoubleClickJudged(object? sender, CanvasDoubleClickDecision decision)
    {
        trace.Write(
            CanvasInputTraceText.DoubleClickArea,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{decision.Verdict} intervalMs={decision.IntervalMs:F1} dx={decision.Offset?.X:F1} dy={decision.Offset?.Y:F1} editing={interaction?.EditingObjectId ?? TraceNone}"));
    }

    private void OnTraceGettingFocus(object? sender, GettingFocusEventArgs args)
    {
        trace.Write(
            CanvasInputTraceText.FocusArea,
            $"getting {CanvasInputTraceText.Describe(args.OldFocusedElement)} -> {CanvasInputTraceText.Describe(args.NewFocusedElement)} state={args.FocusState} device={args.InputDevice}");
    }

    private void OnTraceGotFocus(object? sender, FocusManagerGotFocusEventArgs args)
    {
        var state = args.NewFocusedElement is UIElement element ? element.FocusState : FocusState.Unfocused;
        trace.Write(CanvasInputTraceText.FocusArea, $"got {CanvasInputTraceText.Describe(args.NewFocusedElement)} state={state}");
    }
}
