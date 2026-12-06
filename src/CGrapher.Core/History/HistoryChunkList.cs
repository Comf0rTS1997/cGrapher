using System.Collections;

namespace CGrapher.Core.History;

/// <summary>Immutable list stored in fixed-size chunks; a capture reuses every chunk of the previous list it still equals, so undo steps share memory.</summary>
internal sealed class HistoryChunkList<T> : IReadOnlyList<T>
    where T : class
{
    // A power of two keeps the index arithmetic to a shift and a mask.
    private const int ChunkShift = 7;
    private const int ChunkLength = 1 << ChunkShift;
    private const int ChunkMask = ChunkLength - 1;

    private readonly T[][] chunks;

    private HistoryChunkList(T[][] chunks, int count)
    {
        this.chunks = chunks;
        Count = count;
    }

    public int Count { get; }

    public T this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            return chunks[index >> ChunkShift][index & ChunkMask];
        }
    }

    /// <summary>Copies the items, sharing each chunk of the previous list whose items are all equal to the new ones at the same positions.</summary>
    public static HistoryChunkList<T> Capture(IReadOnlyList<T> items, HistoryChunkList<T>? previous)
    {
        ArgumentNullException.ThrowIfNull(items);
        var chunkCount = (items.Count + ChunkMask) >> ChunkShift;
        var chunks = new T[chunkCount][];
        for (var chunk = 0; chunk < chunkCount; chunk++)
        {
            var start = chunk << ChunkShift;
            var length = Math.Min(ChunkLength, items.Count - start);
            var shared = previous is not null && chunk < previous.chunks.Length ? previous.chunks[chunk] : null;
            chunks[chunk] = shared is not null && Matches(shared, items, start, length) ? shared : Copy(items, start, length);
        }

        return new HistoryChunkList<T>(chunks, items.Count);
    }

    /// <summary>True when both lists hold equal items in the same order; shared chunks are skipped without comparing their items.</summary>
    public bool ContentEquals(HistoryChunkList<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Count != other.Count)
        {
            return false;
        }

        for (var chunk = 0; chunk < chunks.Length; chunk++)
        {
            if (!ReferenceEquals(chunks[chunk], other.chunks[chunk]) && !chunks[chunk].AsSpan().SequenceEqual(other.chunks[chunk]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Number of chunks this list stores in the very same arrays as the other list.</summary>
    internal int SharedChunkCount(HistoryChunkList<T> other) =>
        chunks.Zip(other.chunks).Count(pair => ReferenceEquals(pair.First, pair.Second));

    public IEnumerator<T> GetEnumerator()
    {
        foreach (var chunk in chunks)
        {
            foreach (var item in chunk)
            {
                yield return item;
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool Matches(T[] shared, IReadOnlyList<T> items, int start, int length)
    {
        if (shared.Length != length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < length; i++)
        {
            if (!comparer.Equals(shared[i], items[start + i]))
            {
                return false;
            }
        }

        return true;
    }

    private static T[] Copy(IReadOnlyList<T> items, int start, int length)
    {
        var copy = new T[length];
        for (var i = 0; i < length; i++)
        {
            copy[i] = items[start + i];
        }

        return copy;
    }
}
