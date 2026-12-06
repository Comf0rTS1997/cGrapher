using CGrapher.Core.Geometry;

namespace CGrapher.Core.Spatial;

/// <summary>Uniform grid of world cells listing the items whose bounds touch them; items spanning many cells are kept in one list checked by every query.</summary>
internal sealed class SpatialGrid
{
    /// <summary>World size of a cell: a few shapes across, so a 100 % viewport touches a dozen cells.</summary>
    public const double CellSize = 512;

    // Long wires and big sections would otherwise fill thousands of cells.
    private const int MaxCellsPerAxis = 8;
    private const int RowShift = 32;

    // Cell numbers stay well inside int range, so spans and keys never overflow.
    private const int CellLimit = int.MaxValue / 2;

    private readonly Dictionary<long, List<int>> cells = [];
    private readonly HashSet<int> oversized = [];

    public void Clear()
    {
        cells.Clear();
        oversized.Clear();
    }

    public void Insert(int item, GeoRect bounds)
    {
        if (!TryGetCells(bounds, out var range))
        {
            oversized.Add(item);
            return;
        }

        for (var row = range.Top; row <= range.Bottom; row++)
        {
            for (var column = range.Left; column <= range.Right; column++)
            {
                var key = Key(column, row);
                if (!cells.TryGetValue(key, out var list))
                {
                    list = [];
                    cells.Add(key, list);
                }

                list.Add(item);
            }
        }
    }

    /// <summary>Removes an item inserted with exactly these bounds.</summary>
    public void Remove(int item, GeoRect bounds)
    {
        if (!TryGetCells(bounds, out var range))
        {
            oversized.Remove(item);
            return;
        }

        for (var row = range.Top; row <= range.Bottom; row++)
        {
            for (var column = range.Left; column <= range.Right; column++)
            {
                if (cells.TryGetValue(Key(column, row), out var list))
                {
                    list.Remove(item);
                }
            }
        }
    }

    /// <summary>Adds every item whose cells touch the area without allocating; the caller still checks the exact bounds.</summary>
    public void Query(GeoRect area, HashSet<int> output)
    {
        foreach (var item in oversized)
        {
            output.Add(item);
        }

        var range = CellRange(area);
        var columns = (long)range.Right - range.Left + 1;
        var rows = (long)range.Bottom - range.Top + 1;

        // A query covering more cells than exist walks the cells instead of the area.
        if (columns * rows > cells.Count)
        {
            foreach (var (key, list) in cells)
            {
                if (range.Contains(ColumnOf(key), RowOf(key)))
                {
                    AddAll(list, output);
                }
            }

            return;
        }

        for (var row = range.Top; row <= range.Bottom; row++)
        {
            for (var column = range.Left; column <= range.Right; column++)
            {
                if (cells.TryGetValue(Key(column, row), out var list))
                {
                    AddAll(list, output);
                }
            }
        }
    }

    // UnionWith would box the list's enumerator on every call.
    private static void AddAll(List<int> items, HashSet<int> output)
    {
        foreach (var item in items)
        {
            output.Add(item);
        }
    }

    private static bool TryGetCells(GeoRect bounds, out CellSpan range)
    {
        range = CellRange(bounds);
        return range.Right - range.Left < MaxCellsPerAxis && range.Bottom - range.Top < MaxCellsPerAxis;
    }

    private static CellSpan CellRange(GeoRect bounds) => new(Cell(bounds.X), Cell(bounds.Y), Cell(bounds.Right), Cell(bounds.Bottom));

    private static int Cell(double coordinate) => (int)Math.Clamp(Math.Floor(coordinate / CellSize), -CellLimit, CellLimit);

    private static long Key(int column, int row) => ((long)row << RowShift) | (uint)column;

    private static int ColumnOf(long key) => unchecked((int)key);

    private static int RowOf(long key) => (int)(key >> RowShift);

    private readonly record struct CellSpan(int Left, int Top, int Right, int Bottom)
    {
        public bool Contains(int column, int row) => column >= Left && column <= Right && row >= Top && row <= Bottom;
    }
}
