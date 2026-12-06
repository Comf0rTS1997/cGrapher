using System.Globalization;

namespace CGrapher.App.Canvas;

/// <summary>Per-frame timings of one benchmark segment in milliseconds, summarised as median, p95 and max.</summary>
internal sealed class CanvasBenchmarkTimings(string name)
{
    private const double Median = .5;
    private const double Percentile95 = .95;

    private readonly List<double> frames = [];
    private readonly List<double> draws = [];
    private readonly List<double> flushes = [];
    private readonly List<double> minimaps = [];
    private readonly List<double> gpuWaits = [];
    private readonly List<double> inputs = [];

    public string Name { get; } = name;

    public int Count => frames.Count;

    /// <summary>Draw is the renderer's own CPU time, flush the drawing session closing (Direct2D's batched work); frame is both.</summary>
    public void Add(double inputMs, double drawMs, double flushMs, double minimapMs, double gpuWaitMs)
    {
        inputs.Add(inputMs);
        draws.Add(drawMs);
        flushes.Add(flushMs);
        frames.Add(drawMs + flushMs);
        minimaps.Add(minimapMs);
        gpuWaits.Add(gpuWaitMs);
    }

    public static string Header =>
        "| Segment | frames | frame CPU median | frame p95 | frame max | draw median | flush median | minimap median | minimap p95 | GPU wait median | input median | input p95 |";

    public static string Divider => "|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|";

    public string Row() => string.Create(
        CultureInfo.InvariantCulture,
        $"| {Name} | {Count} | {Quantile(frames, Median):0.00} | {Quantile(frames, Percentile95):0.00} | {frames.Max():0.00} | {Quantile(draws, Median):0.00} | {Quantile(flushes, Median):0.00} | {Quantile(minimaps, Median):0.00} | {Quantile(minimaps, Percentile95):0.00} | {Quantile(gpuWaits, Median):0.00} | {Quantile(inputs, Median):0.00} | {Quantile(inputs, Percentile95):0.00} |");

    // Nearest rank, so a percentile of few frames is a frame that really happened.
    private static double Quantile(List<double> values, double fraction)
    {
        var sorted = values.Order().ToArray();
        return sorted[Math.Clamp((int)Math.Ceiling(fraction * sorted.Length) - 1, 0, sorted.Length - 1)];
    }
}
