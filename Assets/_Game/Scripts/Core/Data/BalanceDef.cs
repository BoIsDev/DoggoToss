using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>Immutable, versioned snapshot of every balance number the game reads.</summary>
    public sealed class BalanceDef
    {
        public int Version { get; }
        public IReadOnlyList<ItemDef> Items { get; }
        public IReadOnlyList<EnemyDef> Enemies { get; }
        public IReadOnlyList<WaveDef> Waves { get; }
        public EconomyDef Economy { get; }
        public CombatDef Combat { get; }
        public ShopDef Shop { get; }
        /// <summary>M44: the start kits a run chooses from (levels 2–5); null = the GD start (level 1).</summary>
        public IReadOnlyList<StartKit> StartKits { get; }
        /// <summary>M44: the smart shop (levels 2–5); null = the GD shop (level 1).</summary>
        public ShopRules ShopRules { get; }

        public BalanceDef(int version, IEnumerable<ItemDef> items, IEnumerable<EnemyDef> enemies,
            IEnumerable<WaveDef> waves, EconomyDef economy, CombatDef combat, ShopDef shop,
            IReadOnlyList<StartKit> startKits = null, ShopRules shopRules = null)
        {
            StartKits = startKits;
            ShopRules = shopRules;
            Version = version;
            Items = items.ToArray();
            Enemies = enemies.ToArray();
            Waves = waves.ToArray();
            Economy = economy;
            Combat = combat;
            Shop = shop;
            foreach (var i in Items) if (!_items.ContainsKey(i.Id)) _items.Add(i.Id, i);
            foreach (var e in Enemies) if (!_enemies.ContainsKey(e.Code)) _enemies.Add(e.Code, e);
        }

        // Lookup tables: called mid-battle on every leak and summon, so no LINQ/closure per call.
        readonly Dictionary<string, ItemDef> _items = new Dictionary<string, ItemDef>();
        readonly Dictionary<char, EnemyDef> _enemies = new Dictionary<char, EnemyDef>();

        public ItemDef Item(string id) => _items[id];
        public EnemyDef Enemy(char code) => _enemies[code];

        /// <summary>M(level) = 1 + 0.6 × (level − 1).</summary>
        public static float LevelMultiplier(int level) => 1f + 0.6f * (level - 1);

        /// <summary>H(wave) = 45 + 55 × wave.</summary>
        public static int WaveHp(int wave) => 45 + 55 * wave;
    }
}
