using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    public sealed class ItemDef
    {
        public string Id { get; }
        public string Name { get; }
        public ItemKind Kind { get; }
        public Footprint Footprint { get; }
        public int Price { get; }
        public float BaseDamage { get; }
        public float Cooldown { get; }
        public float Range { get; }
        public TargetMask Targets { get; }
        public IReadOnlyDictionary<string, float[]> LevelStats { get; }

        public ItemDef(string id, string name, ItemKind kind, Footprint footprint, int price,
            float baseDamage, float cooldown, float range, TargetMask targets,
            IReadOnlyDictionary<string, float[]> levelStats)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Footprint = footprint;
            Price = price;
            BaseDamage = baseDamage;
            Cooldown = cooldown;
            Range = range;
            Targets = targets;
            LevelStats = levelStats?.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray())
                         ?? new Dictionary<string, float[]>();
        }

        /// <summary>Per-level stat, level is 1-based. Returns 0 when the item has no such stat.</summary>
        public float LevelStat(string key, int level) =>
            LevelStats.TryGetValue(key, out var values) ? values[level - 1] : 0f;
    }
}
