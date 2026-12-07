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
