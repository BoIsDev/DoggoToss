using System;
using System.Collections.Generic;

namespace DoggoToss.Core
{
    /// <summary>Fixed 4×4 backpack. Only real footprint cells are occupied (the L gap stays free).</summary>
    public sealed class BackpackGrid
    {
        public const int Width = 4;
        public const int Height = 4;
        const int Empty = -1;

        readonly int[,] _cells = new int[Width, Height];
        readonly Dictionary<int, (ItemInstance item, Cell anchor)> _items = new Dictionary<int, (ItemInstance, Cell)>();

        public BackpackGrid()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    _cells[x, y] = Empty;
        }

        public IEnumerable<ItemInstance> Items
        {
            get { foreach (var e in _items.Values) yield return e.item; }
        }

        public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

        /// <summary>-1 when the cell is empty or out of bounds.</summary>
        public int UidAt(Cell c) => InBounds(c) ? _cells[c.X, c.Y] : Empty;

        public ItemInstance Get(int uid) => _items.TryGetValue(uid, out var e) ? e.item : null;

        public bool TryGetAnchor(int uid, out Cell anchor)
        {
            var found = _items.TryGetValue(uid, out var e);
            anchor = found ? e.anchor : default;
            return found;
        }

        public IReadOnlyList<Cell> CellsOf(int uid)
        {
            if (!_items.TryGetValue(uid, out var e)) return Array.Empty<Cell>();
            var cells = new List<Cell>(e.item.Def.Footprint.Cells.Count);
            foreach (var c in e.item.Def.Footprint.Cells) cells.Add(e.anchor + c);
            return cells;
        }

        public bool CanPlace(ItemDef def, Cell anchor, int ignoreUid = Empty)
        {
            foreach (var offset in def.Footprint.Cells)
            {
                var c = anchor + offset;
                if (!InBounds(c)) return false;
                var occupant = _cells[c.X, c.Y];
                if (occupant != Empty && occupant != ignoreUid) return false;
            }
            return true;
        }

        /// <summary>Uids under the footprint at anchor, excluding ignoreUid; out-of-bounds cells are skipped.</summary>
        public IReadOnlyCollection<int> OverlappedUids(ItemDef def, Cell anchor, int ignoreUid)
        {
            var set = new HashSet<int>();
            foreach (var offset in def.Footprint.Cells)
            {
                var uid = UidAt(anchor + offset);
                if (uid != Empty && uid != ignoreUid) set.Add(uid);
            }
            return set;
        }

        public void Place(ItemInstance item, Cell anchor)
        {
            if (_items.ContainsKey(item.Uid) || !CanPlace(item.Def, anchor))
                throw new InvalidOperationException($"Cannot place {item.Def.Id}#{item.Uid} at {anchor}");
            foreach (var offset in item.Def.Footprint.Cells)
            {
                var c = anchor + offset;
                _cells[c.X, c.Y] = item.Uid;
            }
            _items[item.Uid] = (item, anchor);
        }

        public bool Remove(int uid)
        {
            if (!_items.TryGetValue(uid, out var e)) return false;
            foreach (var offset in e.item.Def.Footprint.Cells)
            {
                var c = e.anchor + offset;
                _cells[c.X, c.Y] = Empty;
            }
            _items.Remove(uid);
            return true;
        }
    }
}
