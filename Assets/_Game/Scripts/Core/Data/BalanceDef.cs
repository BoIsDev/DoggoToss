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

        public BalanceDef(int version, IEnumerable<ItemDef> items, IEnumerable<EnemyDef> enemies,
            IEnumerable<WaveDef> waves, EconomyDef economy, CombatDef combat, ShopDef shop)
        {
            Version = version;
            Items = items.ToArray();
            Enemies = enemies.ToArray();
            Waves = waves.ToArray();
            Economy = economy;
            Combat = combat;
            Shop = shop;
        }

        public ItemDef Item(string id) => Items.First(i => i.Id == id);
        public EnemyDef Enemy(char code) => Enemies.First(e => e.Code == code);

        /// <summary>M(level) = 1 + 0.6 × (level − 1).</summary>
        public static float LevelMultiplier(int level) => 1f + 0.6f * (level - 1);

        /// <summary>H(wave) = 45 + 55 × wave.</summary>
        public static int WaveHp(int wave) => 45 + 55 * wave;
    }
}
