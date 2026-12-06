namespace CGrapher.Pdf;

/// <summary>PNG row filters for Flate image data (/Predictor 15): each row gets the filter that leaves the smallest residuals, which compresses far better than raw samples.</summary>
internal static class PdfPngPredictor
{
    /// <summary>The /Predictor value meaning "PNG, filter chosen per row".</summary>
    public const int OptimumPredictor = 15;

    private const int FilterCount = 5;
    private const byte None = 0;
    private const byte Sub = 1;
    private const byte Up = 2;
    private const byte Average = 3;
    private const byte Paeth = 4;

    /// <summary>Rows of samples, each prefixed with its filter type byte.</summary>
    public static byte[] Filter(ReadOnlySpan<byte> samples, int width, int height, int bytesPerPixel)
    {
        var stride = width * bytesPerPixel;
        if (samples.Length != stride * height)
        {
            throw new ArgumentException($"Expected {stride * height} sample bytes for {width}×{height} pixels, got {samples.Length}.", nameof(samples));
        }

        var output = new byte[(stride + 1) * height];
        var candidate = new byte[stride];
        var best = new byte[stride];
        var previous = new byte[stride];
        for (var row = 0; row < height; row++)
        {
            var current = samples.Slice(row * stride, stride);
            var bestType = None;
            var bestScore = long.MaxValue;
            for (var type = None; type < FilterCount; type++)
            {
                var score = Apply(type, current, previous, bytesPerPixel, candidate);
                if (score < bestScore)
                {
                    (bestScore, bestType) = (score, type);
                    candidate.CopyTo(best, 0);
                }
            }

            output[row * (stride + 1)] = bestType;
            best.CopyTo(output, (row * (stride + 1)) + 1);
            current.CopyTo(previous);
        }

        return output;
    }

    // Filters one row and scores it by the sum of its residuals read as signed bytes, the usual heuristic.
    private static long Apply(byte type, ReadOnlySpan<byte> row, ReadOnlySpan<byte> above, int bytesPerPixel, Span<byte> output)
    {
        long score = 0;
        for (var i = 0; i < row.Length; i++)
        {
            var left = i >= bytesPerPixel ? row[i - bytesPerPixel] : 0;
            var upperLeft = i >= bytesPerPixel ? above[i - bytesPerPixel] : 0;
            var prediction = type switch
            {
                Sub => left,
                Up => above[i],
                Average => (left + above[i]) >> 1,
                Paeth => PaethPredictor(left, above[i], upperLeft),
                _ => 0,
            };
            var residual = (byte)(row[i] - prediction);
            output[i] = residual;
            score += Math.Abs((int)(sbyte)residual);
        }

        return score;
    }

    private static int PaethPredictor(int left, int above, int upperLeft)
    {
        var estimate = left + above - upperLeft;
        var toLeft = Math.Abs(estimate - left);
        var toAbove = Math.Abs(estimate - above);
        var toUpperLeft = Math.Abs(estimate - upperLeft);
        if (toLeft <= toAbove && toLeft <= toUpperLeft)
        {
            return left;
        }

        return toAbove <= toUpperLeft ? above : upperLeft;
    }
}
