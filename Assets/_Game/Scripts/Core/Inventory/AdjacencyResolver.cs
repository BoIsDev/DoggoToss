using System;
using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>
    /// GD 3.2: a support buffs an attack item when any of their real cells share an edge (no diagonals, the L gap
    /// is not a cell). Each source counts once; per stat the strongest source wins; supports never buff supports.
    /// </summary>
    public static class AdjacencyResolver
    {
        static readonly Cell[] Neighbours = { new Cell(1, 0), new Cell(-1, 0), new Cell(0, 1), new Cell(0, -1) };

        /// <summary>
        /// Attack items a support would buff if its footprint sat at <paramref name="anchor"/> (drag preview, M7 E3).
        /// The support's own current cells (uid <paramref name="self"/>) are ignored: it is the one moving.
        /// </summary>
        public static List<int> WouldBuff(BackpackGrid bag, ItemDef support, Cell anchor, int self)
        {
            var result = new List<int>();
            if (support.Kind != ItemKind.Support) return result;
            foreach (var offset in support.Footprint.Cells)
                foreach (var n in Neighbours)
                {
                    int uid = bag.UidAt(anchor + offset + n);
                    if (uid == -1 || uid == self || result.Contains(uid)) continue;
                    if (bag.Get(uid).Def.Kind == ItemKind.Attack) result.Add(uid);
                }
            return result;
        }

        public static IReadOnlyDictionary<int, Buffs> Resolve(BackpackGrid bag)
        {
            var result = new Dictionary<int, Buffs>();
            foreach (var item in bag.Items)
            {
                if (item.Def.Kind != ItemKind.Attack) continue;

                var sources = new HashSet<int>();
                foreach (var cell in bag.CellsOf(item.Uid))
                    foreach (var n in Neighbours)
                    {
                        int uid = bag.UidAt(cell + n);
                        if (uid == -1 || uid == item.Uid) continue;
                        if (bag.Get(uid).Def.Kind == ItemKind.Support) sources.Add(uid);
                    }
                if (sources.Count == 0) continue;

                float cd = 0f, dmg = 0f, crit = 0f;
                foreach (var uid in sources)
                {
                    var s = bag.Get(uid);
                    cd = Math.Max(cd, s.Def.LevelStat(StatKeys.CdReduction, s.Level));
                    dmg = Math.Max(dmg, s.Def.LevelStat(StatKeys.DmgBonus, s.Level));
                    crit = Math.Max(crit, s.Def.LevelStat(StatKeys.CritBonus, s.Level));
                }
                result[item.Uid] = new Buffs(cd, dmg, crit, sources.OrderBy(u => u).ToArray());
            }
            return result;
        }
    }
}
