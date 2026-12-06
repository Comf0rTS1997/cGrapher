using System.Globalization;
using System.Text;

namespace CGrapher.Bench;

/// <summary>Formats results as console lines and as a markdown table with one column group per diagram size.</summary>
internal static class BenchReport
{
    private const string Missing = "-";

    public static string Line(BenchResult result) => double.IsNaN(result.MedianMs)
        ? Invariant($"[{result.Size}] {result.Name}: {result.Note}")
        : Invariant($"[{result.Size}] {result.Name}: median {result.MedianMs:0.000} ms, p95 {result.P95Ms:0.000} ms, max {result.MaxMs:0.000} ms, {result.AllocatedKbPerOp:0.0} KB/op (n={result.Count})");

    /// <summary>Rows are benchmarks in run order; each size gets median, p95 and allocation columns.</summary>
    public static string Markdown(string title, IReadOnlyList<BenchResult> results)
    {
        var sizes = results.Select(result => result.Size).Distinct().ToArray();
        var names = results.Select(result => result.Name).Distinct().ToArray();
        var byKey = results.ToDictionary(result => (result.Size, result.Name));
        var text = new StringBuilder();
        text.AppendLine(Invariant($"# {title}"));
        text.AppendLine();
        text.AppendLine(Invariant($"{Environment.ProcessorCount} logical cores, {System.Runtime.InteropServices.RuntimeInformation.OSDescription}, .NET {Environment.Version}; times in ms (median / p95), allocations in KB per operation."));
        text.AppendLine();
        text.Append("| Benchmark |");
        foreach (var size in sizes)
        {
            text.Append(Invariant($" {size} median | {size} p95 | {size} KB/op |"));
        }

        text.AppendLine();
        text.Append("|---|");
        text.AppendLine(string.Concat(Enumerable.Repeat("---:|---:|---:|", sizes.Length)));
        foreach (var name in names)
        {
            text.Append(Invariant($"| {name} |"));
            foreach (var size in sizes)
            {
                text.Append(byKey.TryGetValue((size, name), out var result) ? Cells(result) : Invariant($" {Missing} | {Missing} | {Missing} |"));
            }

            text.AppendLine();
        }

        return text.ToString();
    }

    private static string Cells(BenchResult result) => double.IsNaN(result.MedianMs)
        ? Invariant($" {result.Note} | {Missing} | {Missing} |")
        : Invariant($" {result.MedianMs:0.000} | {result.P95Ms:0.000} | {result.AllocatedKbPerOp:0.0} |");

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
