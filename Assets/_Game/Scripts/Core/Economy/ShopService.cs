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
        /// <summary>M37 (step 6): this wave's rewarded ad was used (saved).</summary>
        public bool AdBonusUsed { get; private set; }
        /// <summary>
        /// M55 (user): offered to a player who cannot pay for a reroll, once per wave. It used to give a free reroll, which
        /// was useless with no coins to buy; now it pays coins (<see cref="AdCoins"/>).
        /// </summary>
        public bool CanAdCoins => !AdBonusUsed && Wave >= 1 && _run.Coins < RerollCost;
        /// <summary>M55: what the ad pays: enough to buy the dearest card on sale (all sold: the dearest card).</summary>
        public int AdCoins
        {
            get
            {
                int best = 0, any = 0;
                foreach (var c in _cards)
                {
                    if (c.Item == null) continue;
                    any = Math.Max(any, c.Price);
                    if (!c.Sold) best = Math.Max(best, c.Price);
                }
                return best > 0 ? best : any;
            }
        }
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
            AdBonusUsed = false;
            if (firstShop)
            {
                for (int i = 0; i < _cards.Length; i++)
                    _cards[i] = Card(_balance.Item(_balance.Shop.FirstShop[i]), 1);
            }
            else
            {
                Fill(wave);
                var shop = _balance.Shop;
                if (wave == shop.AntiAirGuaranteeWave && !OwnsAntiAir()) Guarantee(shop);
            }
            Changed?.Invoke();
        }

        /// <summary>
        /// GD 5.2: the anti-air item, level 1, in its slot. M44 (smart shop): no item twice — a frisbee already rolled
        /// moves into the slot — and a level-2 deal the slot held moves to another card instead of vanishing.
        /// </summary>
        void Guarantee(ShopDef shop)
        {
            int slot = shop.AntiAirGuaranteeSlot;
            var frisbee = _balance.Item(shop.AntiAirGuaranteeItem);
            var rules = _balance.ShopRules;
            if (rules == null)
            {
                _cards[slot] = Card(frisbee, 1);
                return;
            }
            int at = Array.FindIndex(_cards, c => c.Item == frisbee);
            bool deal = _cards[slot].Level == 2 || (at >= 0 && _cards[at].Level == 2);
            if (at >= 0 && at != slot) _cards[at] = _cards[slot];
            _cards[slot] = Card(frisbee, 1);
            if (deal && !_cards.Any(c => c.Level == 2))
            {
                int other = slot == 0 ? 1 : 0;
                _cards[other] = Card(_cards[other].Item, 2);
            }
        }

        ShopCard Card(ItemDef item, int level) => new ShopCard
        {
            Item = item,
            Level = level,
            Price = level >= 2 && _balance.ShopRules != null ? _balance.ShopRules.Level2Price(item) : item.Price,
        };

        /// <summary>
        /// M44: the enemy a card's item answers in the coming wave, for the "GOOD VS" tag ('\0' = none; always none on
        /// level 1). The boss first, then a kind new to this run, then the most numerous kind.
        /// </summary>
        public char TagFor(int card) =>
            card < 0 || card >= _cards.Length || _cards[card].Item == null ? '\0' : TagFor(_cards[card].Item.Id);

        public char TagFor(string itemId)
        {
            if (_balance.ShopRules == null || Wave < 1 || Wave > _balance.Waves.Count) return '\0';
            string codes = _balance.Waves[Wave - 1].SpawnCodes;
            char best = '\0';
            int bestRank = -1;
            foreach (char c in codes.Distinct())
            {
                if (!Counters.Answers(itemId, c)) continue;
                bool boss = (_balance.Enemy(c).Skills & EnemySkill.Boss) != 0;
                bool fresh = true;
                for (int w = 0; w < Wave - 1 && fresh; w++) fresh = _balance.Waves[w].SpawnCodes.IndexOf(c) < 0;
                int count = codes.Count(x => x == c);
                int rank = (boss ? 1 << 20 : 0) + (fresh ? 1 << 10 : 0) + count;
                if (rank > bestRank) { bestRank = rank; best = c; }
            }
            return best;
        }

        public ShopResult Buy(int card)
        {
            if (card < 0 || card >= _cards.Length || _cards[card].Item == null) return ShopResult.InvalidCard;
            if (_cards[card].Sold) return ShopResult.AlreadySold;
            var item = _cards[card].Item;
            int price = _cards[card].Price;
            if (_run.Coins < price) return ShopResult.NotEnoughCoins;
            if (_run.Stash.FirstEmpty() < 0) return ShopResult.StashFull;

            _run.Coins -= price;
            _inventory.AddToStash(item, _cards[card].Level, price);
            _cards[card].Sold = true;
            Changed?.Invoke();
            return ShopResult.Ok;
        }

        /// <summary>M52 (tutorial): puts a level-1 <paramref name="item"/> on sale on <paramref name="card"/> (the merge lesson needs the twin of a bag toy).</summary>
        public void Offer(int card, ItemDef item)
        {
            if (card < 0 || card >= _cards.Length || item == null) return;
            _cards[card] = Card(item, 1);
            Changed?.Invoke();
        }

        /// <summary>New random cards (no guarantee — GD only guarantees when the shop opens).</summary>
        public bool Reroll()
        {
            if (Wave < 1) return false; // M44: no shop while the kit is chosen
            int cost = RerollCost;
            if (_run.Coins < cost) return false;
            _run.Coins -= cost;
            RerollCount++;
            Fill(Wave);
            Changed?.Invoke();
            return true;
        }

        /// <summary>M55: the coins of a watched ad (once per wave); returns how many were paid (0 = refused).</summary>
        public int ClaimAdCoins()
        {
            if (!CanAdCoins) return 0;
            int coins = AdCoins;
            AdBonusUsed = true;
            _run.Coins += coins;
            Changed?.Invoke();
            return coins;
        }

        internal void RestoreAdBonus(bool used) => AdBonusUsed = used;

        /// <summary>M15 run save: the shop RNG's position.</summary>
        internal uint RngState => _rng.State;

        /// <summary>M15 run save: puts back a saved shop (cards, sold marks, rerolls this Prepare, RNG position).</summary>
        internal void Restore(int wave, int rerolls, ItemDef[] items, bool[] sold, uint rng) =>
            Restore(wave, rerolls, items, null, sold, rng);

        /// <summary>M44: with each card's level (null = all level 1); an empty card (item null) is a run awaiting its kit.</summary>
        internal void Restore(int wave, int rerolls, ItemDef[] items, int[] levels, bool[] sold, uint rng)
        {
            Wave = wave;
            RerollCount = rerolls;
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i] = items[i] == null ? default : Card(items[i], levels == null ? 1 : levels[i]);
                _cards[i].Sold = sold[i];
            }
            _rng.State = rng;
            Changed?.Invoke();
        }

        void Fill(int wave)
        {
            var pool = PoolFor(wave);
            var rules = _balance.ShopRules;
            if (rules == null)
            {
                // GD shop (level 1): uniform, repeats allowed — kept call for call so level-1 rolls never change.
                for (int i = 0; i < _cards.Length; i++)
                    _cards[i] = Card(pool[(int)(_rng.Next() % (uint)pool.Count)], 1);
                return;
            }
            // M44 smart shop: weighted draw without replacement (counters of the coming wave weigh more).
            string codes = wave >= 1 && wave <= _balance.Waves.Count ? _balance.Waves[wave - 1].SpawnCodes : "";
            var left = new List<ItemDef>(pool);
            var weights = new List<int>(pool.Count);
            foreach (var item in pool) weights.Add(codes.Any(c => Counters.Answers(item.Id, c)) ? rules.CounterWeight : 1);
            var allWeights = new List<int>(weights);
            for (int i = 0; i < _cards.Length; i++)
            {
                if (rules.NoDuplicates && left.Count > 0)
                {
                    int pick = Pick(weights);
                    _cards[i] = Card(left[pick], 1);
                    left.RemoveAt(pick);
                    weights.RemoveAt(pick);
                }
                else _cards[i] = Card(pool[Pick(allWeights)], 1); // a pool smaller than the shop repeats
            }
            if (wave >= rules.Level2FromWave && _rng.NextFloat() < rules.Level2Chance)
            {
                int deal = (int)(_rng.Next() % (uint)_cards.Length);
                _cards[deal] = Card(_cards[deal].Item, 2);
            }
        }

        int Pick(IReadOnlyList<int> weights)
        {
            int total = 0;
            foreach (var w in weights) total += w;
            int r = (int)(_rng.Next() % (uint)total);
            for (int i = 0; i < weights.Count; i++)
            {
                r -= weights[i];
                if (r < 0) return i;
            }
            return weights.Count - 1;
        }

        /// <summary>Anti-air anywhere the player owns it (bag or stash) cancels the guarantee (GD 5.2).</summary>
        bool OwnsAntiAir() =>
            _run.Bag.Items.Concat(_run.Stash.Items).Any(i => i.Def.Targets == TargetMask.GroundAndAir);
    }
}
