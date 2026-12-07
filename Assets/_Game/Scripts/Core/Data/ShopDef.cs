using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>GD 5.1–5.2 shop rules: first shop, wave unlocks, card count, anti-air guarantee.</summary>
    public sealed class ShopDef
    {
        public IReadOnlyList<string> FirstShop { get; }
        /// <summary>Item id → first Prepare wave it can appear in.</summary>
        public IReadOnlyDictionary<string, int> UnlockWave { get; }
        public int CardCount { get; }
        public int AntiAirGuaranteeWave { get; }
        public string AntiAirGuaranteeItem { get; }
        public int AntiAirGuaranteeSlot { get; }

        public ShopDef(IEnumerable<string> firstShop, IEnumerable<KeyValuePair<string, int>> unlockWave, int cardCount,
            int antiAirGuaranteeWave, string antiAirGuaranteeItem, int antiAirGuaranteeSlot)
        {
            FirstShop = firstShop.ToArray();
            UnlockWave = unlockWave.ToDictionary(kv => kv.Key, kv => kv.Value);
            CardCount = cardCount;
            AntiAirGuaranteeWave = antiAirGuaranteeWave;
            AntiAirGuaranteeItem = antiAirGuaranteeItem;
            AntiAirGuaranteeSlot = antiAirGuaranteeSlot;
        }
    }
}
