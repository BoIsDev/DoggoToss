using System.Linq;
using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Data
{
    /// <summary>Versioned entry point for every balance number. Runtime code converts it once with ToDef().</summary>
    [CreateAssetMenu(menuName = "DoggoToss/Balance Config", fileName = "BalanceConfig")]
    public sealed class BalanceConfigSO : ScriptableObject
    {
        public int version;
        public ItemSO[] items;
        public EnemySO[] enemies;
        public WaveSO[] waves;
        public EconomySO economy;
        public CombatSO combat;
        public ShopSO shop;

        public BalanceDef ToDef() => new BalanceDef(version,
            items.Select(i => i.ToDef()), enemies.Select(e => e.ToDef()), waves.Select(w => w.ToDef()),
            economy.ToDef(), combat.ToDef(), shop.ToDef());
    }
}
