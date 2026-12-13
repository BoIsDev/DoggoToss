using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    /// <summary>
    /// M44: the smart shop of levels 2–5 — no item twice in a roll, counters of the coming wave weigh double and carry a
    /// tag, and from wave 3 a roll may hold one level-2 card at 1.5× the price. Level 1 rolls exactly as before.
    /// </summary>
    public class SmartShopTests
    {
        static readonly BalanceDef Gd = GdV1.Build();
        static BalanceDef L(int level) => Levels.Build(Gd, level);

        /// <summary>A level's shop on a run that holds the given items in the stash (empty bag).</summary>
        static (RunState run, InventoryService inv, ShopService shop) Shop(int level, uint seed, params string[] owned)
        {
            var b = L(level);
            var run = RunFactory.Empty(b);
            for (int i = 0; i < owned.Length; i++) run.Stash.Put(i, run.CreateItem(b.Item(owned[i])));
            var inv = new InventoryService(run);
            return (run, inv, new ShopService(b, run, inv, seed));
        }

        static string[] Ids(ShopService s) => s.Cards.Select(c => c.Item.Id).ToArray();

        [Test]
        public void Level1_RollsArePinned()
        {
            // Recorded from the M43 shop before M44 touched the roll: level 1 must not change.
            var b = L(1);
            var run = RunFactory.NewRun(b);
            run.Coins = 999;
            var inv = new InventoryService(run);
            var shop = new ShopService(b, run, inv, 12345);
            var seen = new List<string>();
            shop.Open(2, false);
            seen.AddRange(Ids(shop));
            for (int i = 0; i < 3; i++) { shop.Reroll(); seen.AddRange(Ids(shop)); }
            shop.Open(3, false);
            seen.AddRange(Ids(shop));
            Assert.That(string.Join(" ", seen), Is.EqualTo(Level1Pin));
            Assert.That(shop.Cards.All(c => c.Level == 1 && c.Price == c.Item.Price));
            for (int c = 0; c < 3; c++) Assert.That(shop.TagFor(c), Is.EqualTo('\0'), "no tags on level 1");
        }

        const string Level1Pin = "fish-toy fish-toy rubber-chicken fish-toy banana-peel frisbee tennis-ball banana-peel tennis-ball tennis-ball banana-peel kibble-bag rope-knot frisbee frisbee";

        [Test]
        public void NoDuplicates_InAnyRoll()
        {
            for (int level = 2; level <= Levels.Count; level++)
            {
                var (run, _, shop) = Shop(level, (uint)level, "frisbee");
                run.Coins = 1 << 30;
                for (int wave = 1; wave <= 5; wave++)
                {
                    shop.Open(wave, false);
                    for (int i = 0; i < 400; i++)
                    {
                        Assert.That(Ids(shop).Distinct().Count(), Is.EqualTo(3), $"L{level} w{wave}: {string.Join(",", Ids(shop))}");
                        shop.Reroll();
                    }
                }
            }
        }

        [Test]
        public void CounterItems_ComeUpAboutTwiceAsOften()
        {
            // Level 2 wave 2 brings bats: kibble answers them (and mice); the rubber chicken answers nothing in that wave.
            var b = L(2);
            Assert.That(b.Waves[1].SpawnCodes, Does.Contain("A"));
            var (run, _, shop) = Shop(2, 99, "frisbee");
            run.Coins = 1 << 30;
            shop.Open(2, false);
            var count = new Dictionary<string, int>();
            for (int i = 0; i < 5000; i++)
            {
                foreach (var id in Ids(shop)) count[id] = count.TryGetValue(id, out var n) ? n + 1 : 1;
                shop.Reroll();
            }
            Assert.That(b.Waves[1].SpawnCodes.Any(c => Counters.Answers("rubber-chicken", c)), Is.False);
            Assert.That(count["kibble-bag"], Is.GreaterThan(count["rubber-chicken"] * 1.4f), $"kibble {count["kibble-bag"]} vs chicken {count["rubber-chicken"]}");
        }

        [Test]
        public void Level2Card_OnlyFromWave3_AtMostOne_RateNear15Percent()
        {
            var (run, _, shop) = Shop(3, 5, "frisbee");
            run.Coins = 1 << 30;
            shop.Open(2, false);
            for (int i = 0; i < 2000; i++) { Assert.That(shop.Cards.All(c => c.Level == 1), "wave 2"); shop.Reroll(); }
            int rolls = 0, deals = 0;
            for (int wave = 3; wave <= 5; wave++)
            {
                run.Coins = 1 << 30;
                shop.Open(wave, false);
                for (int i = 0; i < 2000; i++)
                {
                    int twos = shop.Cards.Count(c => c.Level == 2);
                    Assert.That(twos, Is.LessThanOrEqualTo(1));
                    rolls++;
                    deals += twos;
                    shop.Reroll();
                }
            }
            Assert.That(deals / (float)rolls, Is.InRange(0.12f, 0.18f));
        }

        [Test]
        public void Level2Card_PriceAndInvested()
        {
            var b = L(2);
            Assert.That(b.ShopRules.Level2Price(b.Item("tennis-ball")), Is.EqualTo(9));
            Assert.That(b.ShopRules.Level2Price(b.Item("fish-toy")), Is.EqualTo(11), "10.5 rounds up");
            var (run, _, shop) = Shop(2, 1, "frisbee");
            run.Coins = 1 << 30;
            shop.Open(4, false);
            for (int i = 0; i < 500 && shop.Cards.All(c => c.Level == 1); i++) shop.Reroll();
            int card = shop.Cards.ToList().FindIndex(c => c.Level == 2);
            Assert.That(card, Is.GreaterThanOrEqualTo(0), "a level-2 card shows up");
            var def = shop.Cards[card].Item;
            int price = shop.Cards[card].Price;
            Assert.That(price, Is.EqualTo(b.ShopRules.Level2Price(def)));
            run.Coins = 100;
            Assert.That(shop.Buy(card), Is.EqualTo(ShopResult.Ok));
            Assert.That(run.Coins, Is.EqualTo(100 - price));
            var bought = run.Stash.Items.First(i => i.Def == def && i.Level == 2);
            Assert.That(bought.Invested, Is.EqualTo(price), "selling refunds half of what was paid, not of 2 copies");
        }

        [Test]
        public void Level2Card_TooDear_IsRefused()
        {
            var (run, _, shop) = Shop(2, 1, "frisbee");
            run.Coins = 1 << 30;
            shop.Open(4, false);
            for (int i = 0; i < 500 && shop.Cards.All(c => c.Level == 1); i++) shop.Reroll();
            int card = shop.Cards.ToList().FindIndex(c => c.Level == 2);
            run.Coins = shop.Cards[card].Price - 1;
            Assert.That(shop.Buy(card), Is.EqualTo(ShopResult.NotEnoughCoins));
        }

        [Test]
        public void Level2Card_Buy_ThenMerge_InvestedAddsUp()
        {
            var b = L(2);
            var (run, inv, shop) = Shop(2, 3, "frisbee");
            run.Coins = 1 << 30;
            shop.Open(5, false);
            for (int i = 0; i < 1000 && !shop.Cards.Any(c => c.Level == 2); i++) shop.Reroll();
            int card = shop.Cards.ToList().FindIndex(c => c.Level == 2);
            var def = shop.Cards[card].Item;
            var owned = run.CreateItem(def, 2);
            run.Bag.Place(owned, new Cell(0, 0)); // merges land on a bag item
            Assert.That(shop.Buy(card), Is.EqualTo(ShopResult.Ok));
            var bought = run.Stash.Items.First(i => i.Uid != owned.Uid && i.Def == def);
            Assert.That(inv.Merge(bought.Uid, owned.Uid).Ok, Is.True);
            Assert.That(owned.Level, Is.EqualTo(3));
            Assert.That(owned.Invested, Is.EqualTo(def.Price * 2 + b.ShopRules.Level2Price(def)));
        }

        [Test]
        public void Guarantee_PutsFrisbeeLevel1InSlot2_KeepsNoDuplicates()
        {
            var b = L(2);
            for (uint seed = 1; seed <= 300; seed++)
            {
                var (_, _, shop) = Shop(2, seed, "tennis-ball"); // no anti-air owned
                shop.Open(b.Shop.AntiAirGuaranteeWave, false);
                var slot = shop.Cards[b.Shop.AntiAirGuaranteeSlot];
                Assert.That(slot.Item.Id, Is.EqualTo("frisbee"), $"seed {seed}");
                Assert.That(slot.Level, Is.EqualTo(1));
                Assert.That(Ids(shop).Distinct().Count(), Is.EqualTo(3), $"seed {seed}: {string.Join(",", Ids(shop))}");
                Assert.That(shop.Cards.Count(c => c.Level == 2), Is.LessThanOrEqualTo(1));
            }
        }

        [Test]
        public void Guarantee_KeepsALevel2DealOnAnotherCard()
        {
            // Over many seeds some wave-3 rolls draw a level-2 card; the guarantee never eats it.
            var b = L(2);
            int deals = 0;
            for (uint seed = 1; seed <= 2000; seed++)
            {
                var (_, _, shop) = Shop(2, seed, "tennis-ball");
                shop.Open(3, false);
                deals += shop.Cards.Count(c => c.Level == 2);
            }
            Assert.That(deals / 2000f, Is.InRange(0.12f, 0.18f));
        }

        [Test]
        public void Tag_PicksBossThenNewThenMostNumerous_OnlyFromTheComingWave()
        {
            // Fish toy answers ratchets (R), turtles (T), iguanas (I) and the King (K).
            var l5 = L(5);
            var (_, _, s5) = Shop(5, 1, "frisbee");
            s5.Open(5, false);
            Assert.That(s5.TagFor("fish-toy"), Is.EqualTo('K'), "the boss first");
            Assert.That(s5.TagFor("bone-biscuit"), Is.EqualTo('\0'), "support items answer nothing");

            var (_, _, s2) = Shop(2, 1, "frisbee");
            s2.Open(2, false);
            Assert.That(s2.TagFor("frisbee"), Is.EqualTo('A'));

            for (int level = 2; level <= Levels.Count; level++)
            {
                var b = L(level);
                var (run, _, shop) = Shop(level, 7, "frisbee");
                run.Coins = 1 << 30;
                for (int wave = 1; wave <= 5; wave++)
                {
                    shop.Open(wave, false);
                    for (int r = 0; r < 30; r++)
                    {
                        for (int c = 0; c < 3; c++)
                        {
                            char tag = shop.TagFor(c);
                            if (tag == '\0') continue;
                            Assert.That(b.Waves[wave - 1].SpawnCodes, Does.Contain(tag.ToString()));
                            Assert.That(Counters.Answers(shop.Cards[c].Item.Id, tag));
                        }
                        shop.Reroll();
                    }
                }
            }
            Assert.That(l5.Waves[4].SpawnCodes, Does.Contain("K"));
        }

        [Test]
        public void Tag_PrefersAKindNewToTheRun_OverTheMostNumerous()
        {
            // Find a level/wave where an item answers both an old, numerous kind and a kind new this wave.
            bool found = false;
            for (int level = 2; level <= Levels.Count && !found; level++)
            {
                var b = L(level);
                for (int wave = 2; wave <= 5 && !found; wave++)
                {
                    string codes = b.Waves[wave - 1].SpawnCodes;
                    string before = string.Concat(b.Waves.Take(wave - 1).Select(w => w.SpawnCodes));
                    if (codes.Any(c => b.Enemy(c).Skills.HasFlag(EnemySkill.Boss))) continue;
                    foreach (var item in b.Items)
                    {
                        var answered = codes.Distinct().Where(c => Counters.Answers(item.Id, c)).ToList();
                        var fresh = answered.Where(c => before.IndexOf(c) < 0).ToList();
                        var old = answered.Where(c => before.IndexOf(c) >= 0).ToList();
                        if (fresh.Count != 1 || old.Count == 0) continue;
                        var (_, _, shop) = Shop(level, 1, "frisbee");
                        shop.Open(wave, false);
                        Assert.That(shop.TagFor(item.Id), Is.EqualTo(fresh[0]), $"L{level} w{wave} {item.Id}");
                        found = true;
                        break;
                    }
                }
            }
            Assert.That(found, "no level has such a wave");
        }
    }
}
