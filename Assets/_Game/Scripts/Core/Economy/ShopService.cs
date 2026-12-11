using System;
using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>
    /// GD 5.1–5.2 shop: 3 level-1 cards from the pool unlocked by the coming wave, reroll cost 2 + rerolls this
    /// Prepare, anti-air guarantee when the shop opens for wave 3. Purchases are all-or-nothing and land in the
    /// stash. Uses its own RNG so combat crits never change what the shop offers.
    /// </summary>
    public sealed class ShopService
    {
        readonly BalanceDef _balance;
        readonly RunState _run;
        readonly InventoryService _inventory;
        readonly ShopCard[] _cards;
        XorShift _rng;

        public IReadOnlyList<ShopCard> Cards => _cards;
        public int RerollCount { get; private set; }
        /// <summary>M37 (step 6): the rewarded reroll of this wave was used (saved).</summary>
        public bool FreeRerollUsed { get; private set; }
        /// <summary>Offered only to a player who cannot pay for a reroll, once per wave.</summary>
        public bool CanFreeReroll => !FreeRerollUsed && _run.Coins < RerollCost;
        public int RerollCost => _balance.Economy.RerollBase + RerollCount;
        public int Wave { get; private set; }

        public event Action Changed;

        public ShopService(BalanceDef balance, RunState run, InventoryService inventory, uint runSeed)
        {
            _balance = balance;
            _run = run;
            _inventory = inventory;
            _cards = new ShopCard[balance.Shop.CardCount];
            _rng = new XorShift(runSeed ^ 0x53484F50u);
        }

        public IReadOnlyList<ItemDef> PoolFor(int wave) =>
            _balance.Items.Where(i => _balance.Shop.UnlockWave.TryGetValue(i.Id, out var w) && w <= wave).ToList();

        public void Open(int wave, bool firstShop)
        {
            Wave = wave;
            RerollCount = 0;
            FreeRerollUsed = false;
            if (firstShop)
            {
                for (int i = 0; i < _cards.Length; i++)
                    _cards[i] = new ShopCard { Item = _balance.Item(_balance.Shop.FirstShop[i]) };
            }
            else
            {
                Fill(wave);
                var shop = _balance.Shop;
                if (wave == shop.AntiAirGuaranteeWave && !OwnsAntiAir())
                    _cards[shop.AntiAirGuaranteeSlot] = new ShopCard { Item = _balance.Item(shop.AntiAirGuaranteeItem) };
            }
            Changed?.Invoke();
        }

        public ShopResult Buy(int card)
        {
            if (card < 0 || card >= _cards.Length || _cards[card].Item == null) return ShopResult.InvalidCard;
            if (_cards[card].Sold) return ShopResult.AlreadySold;
            var item = _cards[card].Item;
            if (_run.Coins < item.Price) return ShopResult.NotEnoughCoins;
            if (_run.Stash.FirstEmpty() < 0) return ShopResult.StashFull;

            _run.Coins -= item.Price;
            _inventory.AddToStash(item);
            _cards[card].Sold = true;
            Changed?.Invoke();
            return ShopResult.Ok;
        }

        /// <summary>New random cards (no guarantee — GD only guarantees when the shop opens).</summary>
        public bool Reroll()
        {
            int cost = RerollCost;
            if (_run.Coins < cost) return false;
            _run.Coins -= cost;
            RerollCount++;
            Fill(Wave);
            Changed?.Invoke();
            return true;
        }

        /// <summary>M37: new cards for an ad, once per wave; the paid ladder (RerollCost) is not touched.</summary>
        public bool FreeReroll()
        {
            if (!CanFreeReroll) return false;
            FreeRerollUsed = true;
            Fill(Wave);
            Changed?.Invoke();
            return true;
        }

        internal void RestoreFreeReroll(bool used) => FreeRerollUsed = used;

        /// <summary>M15 run save: the shop RNG's position.</summary>
        internal uint RngState => _rng.State;

        /// <summary>M15 run save: puts back a saved shop (cards, sold marks, rerolls this Prepare, RNG position).</summary>
        internal void Restore(int wave, int rerolls, ItemDef[] items, bool[] sold, uint rng)
        {
            Wave = wave;
            RerollCount = rerolls;
            for (int i = 0; i < _cards.Length; i++) _cards[i] = new ShopCard { Item = items[i], Sold = sold[i] };
            _rng.State = rng;
            Changed?.Invoke();
        }

        void Fill(int wave)
        {
            var pool = PoolFor(wave);
            for (int i = 0; i < _cards.Length; i++)
                _cards[i] = new ShopCard { Item = pool[(int)(_rng.Next() % (uint)pool.Count)] };
        }

        /// <summary>Anti-air anywhere the player owns it (bag or stash) cancels the guarantee (GD 5.2).</summary>
        bool OwnsAntiAir() =>
            _run.Bag.Items.Concat(_run.Stash.Items).Any(i => i.Def.Targets == TargetMask.GroundAndAir);
    }
}
