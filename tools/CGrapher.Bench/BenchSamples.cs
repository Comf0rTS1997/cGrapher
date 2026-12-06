using System.Diagnostics;

namespace CGrapher.Bench;

/// <summary>Collects timed operations of one benchmark and summarises them as median, p95, max and allocations per operation.</summary>
internal sealed class BenchSamples(string size, string name)
{
    private const double Median = .5;
    private const double Percentile95 = .95;
    private const double BytesPerKilobyte = 1024;

    private readonly List<double> milliseconds = [];
    private long allocatedBytes;

    /// <summary>Times one operation on this thread, allocations included.</summary>
    public void Time(Action operation)
    {
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        operation();
        var elapsed = Stopwatch.GetElapsedTime(start);
        allocatedBytes += GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        milliseconds.Add(elapsed.TotalMilliseconds);
    }

    /// <summary>Runs untimed warm-up operations, then times the given number of them.</summary>
    public BenchResult Repeat(int warmup, int iterations, Action operation)
    {
        for (var i = 0; i < warmup; i++)
        {
            operation();
        }

        for (var i = 0; i < iterations; i++)
        {
            Time(operation);
        }

        return Result();
    }

    public BenchResult Result()
    {
        if (milliseconds.Count == 0)
        {
            throw new InvalidOperationException($"Benchmark '{name}' recorded no samples.");
        }

        var sorted = milliseconds.Order().ToArray();
        return new BenchResult(
            size,
            name,
            sorted.Length,
            Quantile(sorted, Median),
            Quantile(sorted, Percentile95),
            sorted[^1],
            allocatedBytes / BytesPerKilobyte / sorted.Length,
            string.Empty);
    }

    // Nearest-rank quantile, so p95 of few samples is a real sample rather than an interpolation.
    private static double Quantile(double[] sorted, double fraction) =>
        sorted[Math.Clamp((int)Math.Ceiling(fraction * sorted.Length) - 1, 0, sorted.Length - 1)];
}
