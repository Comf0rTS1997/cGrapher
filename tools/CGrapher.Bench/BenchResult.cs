namespace CGrapher.Bench;

/// <summary>Summary of one benchmark on one diagram size; times in milliseconds, allocations in KB per operation.</summary>
internal sealed record BenchResult(string Size, string Name, int Count, double MedianMs, double P95Ms, double MaxMs, double AllocatedKbPerOp, string Note)
{
    /// <summary>A measurement that is a value rather than a timing, such as retained memory.</summary>
    public static BenchResult Value(string size, string name, string note) => new(size, name, 0, double.NaN, double.NaN, double.NaN, double.NaN, note);
}
