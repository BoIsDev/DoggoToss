using System;
using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Data
{
    [CreateAssetMenu(menuName = "DoggoToss/Item", fileName = "Item")]
    public sealed class ItemSO : ScriptableObject
    {
        [Serializable]
        public struct LevelStat
        {
            public string key;
            [Tooltip("Values for level 1..4")] public float[] values;
        }

        public string id;
        public string displayName;
        public ItemKind kind;
        [Tooltip("Cells relative to the top-left anchor; x = column, y = row (down).")]
        public Vector2Int[] footprint;
        public int price;
        public float baseDamage;
        public float cooldown;
        public float range;
        public TargetMask targets;
        public List<LevelStat> levelStats = new List<LevelStat>();

        public void FromDef(ItemDef d)
        {
            id = d.Id;
            displayName = d.Name;
            kind = d.Kind;
            footprint = d.Footprint.Cells.Select(c => new Vector2Int(c.X, c.Y)).ToArray();
            price = d.Price;
            baseDamage = d.BaseDamage;
            cooldown = d.Cooldown;
            range = d.Range;
            targets = d.Targets;
            levelStats = d.LevelStats.OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => new LevelStat { key = kv.Key, values = kv.Value.ToArray() }).ToList();
        }

        public ItemDef ToDef() => new ItemDef(id, displayName, kind,
            new Footprint(footprint.Select(v => new Cell(v.x, v.y))), price, baseDamage, cooldown, range, targets,
            levelStats.ToDictionary(s => s.key, s => s.values));
    }
}
