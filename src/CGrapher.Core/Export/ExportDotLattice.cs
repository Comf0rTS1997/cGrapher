using System.Collections;
using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>Dot centres on a square lattice, row by row, computed on demand so even a huge grid costs no memory.</summary>
public sealed class ExportDotLattice : IReadOnlyList<GeoPoint>
{
    private readonly GeoPoint origin;
    private readonly double step;
    private readonly double firstColumn;
    private readonly double firstRow;

    internal ExportDotLattice(GeoPoint origin, double step, double firstColumn, double firstRow, long columns, long rows)
    {
        this.origin = origin;
        this.step = step;
        this.firstColumn = firstColumn;
        this.firstRow = firstRow;
        Columns = Math.Max(0, columns);
        Rows = Math.Max(0, rows);
    }

    /// <summary>A lattice without dots.</summary>
    public static ExportDotLattice Empty { get; } = new(default, 1, 0, 0, 0, 0);

    public long Columns { get; }

    public long Rows { get; }

    public long LongCount => Columns * Rows;

    /// <summary>Number of dots; throws <see cref="OverflowException"/> past int range, where <see cref="LongCount"/> still answers.</summary>
    public int Count => checked((int)LongCount);

    public GeoPoint this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((long)index, LongCount, nameof(index));
            return At(index % Columns, index / Columns);
        }
    }

    public Enumerator GetEnumerator() => new(this);

    IEnumerator<GeoPoint> IEnumerable<GeoPoint>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private GeoPoint At(long column, long row) => new(origin.X + ((firstColumn + column) * step), origin.Y + ((firstRow + row) * step));

    /// <summary>Walks the dots row by row without allocating.</summary>
    public struct Enumerator : IEnumerator<GeoPoint>
    {
        private readonly ExportDotLattice lattice;
        private long column;
        private long row;

        internal Enumerator(ExportDotLattice lattice)
        {
            this.lattice = lattice;
            column = -1;
            row = 0;
        }

        public readonly GeoPoint Current => lattice.At(column, row);

        readonly object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (lattice.Columns == 0 || row >= lattice.Rows)
            {
                return false;
            }

            column++;
            if (column < lattice.Columns)
            {
                return true;
            }

            column = 0;
            row++;
            return row < lattice.Rows;
        }

        public void Reset()
        {
            column = -1;
            row = 0;
        }

        public readonly void Dispose()
        {
        }
    }
}
