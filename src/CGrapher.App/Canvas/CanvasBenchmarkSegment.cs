namespace CGrapher.App.Canvas;

/// <summary>One scripted part of a frame benchmark: setup, a per-frame step given the progress from 0 to 1, and teardown.</summary>
internal sealed record CanvasBenchmarkSegment(string Name, Action Begin, Action<double> Step, Action End);
