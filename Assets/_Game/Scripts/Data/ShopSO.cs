using System;
using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Data
{
    [CreateAssetMenu(menuName = "DoggoToss/Shop", fileName = "Shop")]
    public sealed class ShopSO : ScriptableObject
    {
        [Serializable]
        public struct Unlock
        {
            public string id;
            public int wave;
        }

        public string[] firstShop;
        public List<Unlock> unlocks = new List<Unlock>();
        public int cardCount;
        public int antiAirGuaranteeWave;
        public string antiAirGuaranteeItem;
        public int antiAirGuaranteeSlot;

        public void FromDef(ShopDef d)
        {
            firstShop = d.FirstShop.ToArray();
            unlocks = d.UnlockWave.OrderBy(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => new Unlock { id = kv.Key, wave = kv.Value }).ToList();
            cardCount = d.CardCount;
            antiAirGuaranteeWave = d.AntiAirGuaranteeWave;
            antiAirGuaranteeItem = d.AntiAirGuaranteeItem;
            antiAirGuaranteeSlot = d.AntiAirGuaranteeSlot;
        }

        public ShopDef ToDef() => new ShopDef(firstShop,
            unlocks.Select(u => new KeyValuePair<string, int>(u.id, u.wave)), cardCount,
            antiAirGuaranteeWave, antiAirGuaranteeItem, antiAirGuaranteeSlot);
    }
}
