using System.Collections.Generic;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Resolves starting cells on the bottom-aligned interior grid.</summary>
    public sealed class TruckLayoutSolver
    {
        private readonly Rect _interior;
        private readonly Rect _cab;
        private readonly Vector2Int _cabCells;
        private readonly float _doorWidth;
        private readonly int _columns;
        private readonly int _rows;
        private readonly List<Rect> _occupied = new List<Rect>(8);

        public Vector2Int? Table { get; }
        public Vector2Int Frying { get; }
        public Vector2Int Soup { get; }
        public Vector2Int? Driver { get; }

        /// <summary>Reserves the spawn area, then places dining furniture, both stations and the driver in order.
        /// A cab keeps the driver out of the kitchen.</summary>
        public TruckLayoutSolver(Rect interior, float doorWidth, Vector2Int table, Vector2Int frying, Vector2Int soup, Vector2Int driver,
            Rect cab = default)
        {
            _interior = interior;
            _cab = cab;
            _cabCells = Vector2Int.FloorToInt(cab.size + Vector2.one * TruckArea.PlacementTolerance -
                Vector2.right * TruckArea.DashboardDepth);
            _doorWidth = doorWidth;
            _columns = Mathf.FloorToInt(interior.width + TruckArea.PlacementTolerance);
            _rows = Mathf.FloorToInt(interior.height + TruckArea.PlacementTolerance);
            _occupied.Add(Box(interior.center, 1f));
            Table = Find(table, true, false);
            if (Table.HasValue)
            {
                _occupied.Add(Box(TableCenter, TruckSeats.TableSize));
                for (int i = 0; i < 4; i++)
                    _occupied.Add(Box(TruckSeats.SeatPosition(TableCenter, i), 1f));
            }
            Frying = Station(frying);
            _occupied.Add(Box(CellCenter(Frying), 1f));
            Soup = Station(soup);
            _occupied.Add(Box(CellCenter(Soup), 1f));
            Driver = InCab ? CabCell(driver) : Find(driver, false, false) ?? Find(driver, false, true);
        }

        /// <summary>World center of the table, or the truck center for hidden furniture.</summary>
        public Vector2 TableCenter => Table.HasValue ? DiningCenter(Table.Value) : _interior.center;

        /// <summary>Converts a left-to-right, top-to-bottom cell to world coordinates.</summary>
        public Vector2 CellCenter(Vector2Int cell) =>
            _interior.min + new Vector2(cell.x + 0.5f, _rows - cell.y - 0.5f);

        /// <summary>Converts a driver cell, counted inside the cab when there is one.</summary>
        public Vector2 DriverCenter(Vector2Int cell) => InCab
            ? _cab.min + new Vector2(cell.x + 0.5f, Mathf.FloorToInt(_cab.height + TruckArea.PlacementTolerance) - cell.y - 0.5f)
            : CellCenter(cell);

        private bool InCab => _cab.width > 0f;

        private Vector2Int CabCell(Vector2Int request) =>
            Vector2Int.Max(Vector2Int.zero, Vector2Int.Min(_cabCells - Vector2Int.one, request));

        private Vector2 DiningCenter(Vector2Int cell) => CellCenter(cell) + new Vector2(0.5f, -0.5f);

        private Vector2Int Station(Vector2Int request) =>
            Find(request, false, false) ?? Find(request, false, true).Value;

#if UNITY_EDITOR
        public enum Furniture { Table, Frying, Soup, Driver }

        /// <summary>Converts a furniture pivot to its nearest requested cell, including outside the truck.</summary>
        public Vector2Int WorldCell(Vector2 position, Furniture item)
        {
            Vector2 delta = position - Pivot(Vector2Int.zero, item);
            return Vector2Int.RoundToInt(new Vector2(delta.x, -delta.y));
        }

        /// <summary>Returns the world pivot for a requested cell.</summary>
        public Vector2 Pivot(Vector2Int cell, Furniture item) =>
            item == Furniture.Table ? DiningCenter(cell) : item == Furniture.Driver ? DriverCenter(cell) : CellCenter(cell);

        /// <summary>Checks the exact result that Play would produce after changing just one request.</summary>
        public bool CanMove(Furniture item, Vector2Int cell, Data.TruckLayoutTuning tuning)
        {
            if (InCab && item == Furniture.Driver) return CabCell(cell) == cell;
            bool dining = item == Furniture.Table;
            if (cell.x < 0 || cell.y < 0 || cell.x >= _columns || cell.y >= _rows) return false;
            if (!dining && TruckArea.BlocksDoor(_interior, _doorWidth, Box(CellCenter(cell), 1f))) return false;
            var next = new TruckLayoutSolver(_interior, _doorWidth,
                dining ? cell : tuning.Table, item == Furniture.Frying ? cell : tuning.Frying,
                item == Furniture.Soup ? cell : tuning.Soup, item == Furniture.Driver ? cell : tuning.Driver, _cab);
            return next.Table == (dining ? cell : Table)
                && next.Frying == (item == Furniture.Frying ? cell : Frying)
                && next.Soup == (item == Furniture.Soup ? cell : Soup)
                && next.Driver == (item == Furniture.Driver ? cell : Driver);
        }

        /// <summary>Uses the normal distance and tie order while keeping all other placements fixed.</summary>
        public Vector2Int? NearestMove(Furniture item, Vector2Int request, Data.TruckLayoutTuning tuning) =>
            InCab && item == Furniture.Driver ? CabCell(request) :
            Find(request, item == Furniture.Table, false, cell => CanMove(item, cell, tuning));
#endif

        private Vector2Int? Find(Vector2Int request, bool dining, bool allowDoor,
            System.Func<Vector2Int, bool> accepts = null)
        {
            Vector2Int? best = null;
            long distance = long.MaxValue;
            // Scan in tie-break order. Dining needs one seat beyond each side of the 2x2 table.
            int first = dining ? 1 : 0;
            int margin = dining ? 2 : 0;
            for (int y = first; y < _rows - margin; y++)
            for (int x = first; x < _columns - margin; x++)
            {
                long dx = (long)x - request.x, dy = (long)y - request.y;
                long squared = dx * dx + dy * dy;
                if (squared >= distance) continue;
                var cell = new Vector2Int(x, y);
                if (accepts != null ? !accepts(cell) :
                    dining ? !FitsDining(DiningCenter(cell)) : !Free(Box(CellCenter(cell), 1f), allowDoor))
                    continue;
                if (squared == 0) return cell;
                distance = squared;
                best = cell;
            }
            return best;
        }

        private bool FitsDining(Vector2 center)
        {
            if (!Free(Box(center, TruckSeats.TableSize), false)) return false;
            for (int i = 0; i < 4; i++)
                if (!Free(Box(TruckSeats.SeatPosition(center, i), 1f), false)) return false;
            return true;
        }

        private bool Free(Rect box, bool allowDoor)
        {
            if (!allowDoor && TruckArea.BlocksDoor(_interior, _doorWidth, box)) return false;
            foreach (Rect other in _occupied)
                if (box.Overlaps(other)) return false;
            return true;
        }

        private static Rect Box(Vector2 center, float size) =>
            new Rect(center - Vector2.one * (size * 0.5f), Vector2.one * size);
    }
}
