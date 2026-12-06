using System.Globalization;

namespace CGrapher.Core.Model;

/// <summary>Deterministic per-document id sequence shared by nodes, wires and images.</summary>
internal sealed class DiagramIdGenerator
{
    private const long FirstSequence = 1;

    public long NextSequence { get; private set; } = FirstSequence;

    public string Next(string prefix) => prefix + (NextSequence++).ToString(CultureInfo.InvariantCulture);

    /// <summary>Moves the sequence past the numeric suffix of an existing id so new ids never collide with loaded ones.</summary>
    public void Observe(string id)
    {
        var digitsStart = id.Length;
        while (digitsStart > 0 && char.IsAsciiDigit(id[digitsStart - 1]))
        {
            digitsStart--;
        }

        if (long.TryParse(id.AsSpan(digitsStart), NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value >= NextSequence && value < long.MaxValue)
        {
            NextSequence = value + 1;
        }
    }

    public void Reset(long nextSequence)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(nextSequence, FirstSequence);
        NextSequence = nextSequence;
    }
}
