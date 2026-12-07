using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class ShopServiceTests
    {
        static readonly BalanceDef B = GdV1.Build();

        static (RunState run, InventoryService inv, ShopService shop) New(uint seed = 1)
        {
            var run = RunFactory.NewRun(B);
            var inv = new InventoryService(run);
            return (run, inv, new ShopService(B, run, inv, seed));
        }

        static string[] Ids(ShopService s) => s.Cards.Select(c => c.Item.Id).ToArray();

        static HashSet<string> Pool(int wave) => new HashSet<string>(B.Shop.UnlockWave.Where(kv => kv.Value <= wave).Select(kv => kv.Key));

        [Test]
        public void FirstShop_IsTennisBiscuitFrisbee()
        {
            var (_, _, shop) = New();
            shop.Open(1, true);
            Assert.That(Ids(shop), Is.EqualTo(new[] { "tennis-ball", "bone-biscuit", "frisbee" }));
        }

        [Test]
        public void Pool_Wave1_OnlyWave1Items()
        {
            var (_, _, shop) = New();
            var pool = Pool(1);
            for (int i = 0; i < 300; i++) { shop.Open(1, false); Assert.That(Ids(shop).All(pool.Contains), Is.True); }
        }

        [Test]
        public void Pool_Wave2_AddsChickenKibbleRope_NoMudJar()
        {
            var (_, _, shop) = New();
            var seen = new HashSet<string>();
            for (int i = 0; i < 300; i++) { shop.Open(2, false); seen.UnionWith(Ids(shop)); }
            Assert.That(seen, Is.EquivalentTo(Pool(2)));
            Assert.That(seen, Has.No.Member("mud-ball").And.No.Member("treat-jar"));
        }

        [Test]
        public void Pool_Wave3_All12()
        {
            var (_, _, shop) = New();
            var seen = new HashSet<string>();
            for (int i = 0; i < 500; i++) { shop.Open(4, false); seen.UnionWith(Ids(shop)); }
            Assert.That(seen.Count, Is.EqualTo(12));
        }

        [Test]
        public void Cards_MayRepeat()
        {
            var (_, _, shop) = New();
            bool repeat = false;
            for (int i = 0; i < 200 && !repeat; i++) { shop.Open(1, false); repeat = Ids(shop).Distinct().Count() < 3; }
            Assert.That(repeat, Is.True);
        }

        [Test]
        public void Buy_Ok_ChargesPrice_ToStash_MarksSold()
        {
            var (run, _, shop) = New();
            shop.Open(1, true);
            Assert.That(shop.Buy(0), Is.EqualTo(ShopResult.Ok));
            Assert.That(run.Coins, Is.EqualTo(12));
            Assert.That(run.Stash.Items.Count(i => i.Def.Id == "tennis-ball"), Is.EqualTo(1));
            Assert.That(shop.Cards[0].Sold, Is.True);
            Assert.That(run.Bag.Items.Count(), Is.EqualTo(2), "buying never equips or merges");
        }

        [Test]
        public void Buy_NotEnoughCoins_NoCharge()
        {
            var (run, _, shop) = New();
            shop.Open(1, true);
            run.Coins = 5;
            Assert.That(shop.Buy(2), Is.EqualTo(ShopResult.NotEnoughCoins));
            Assert.That(run.Coins, Is.EqualTo(5));
            Assert.That(shop.Cards[2].Sold, Is.False);
        }

        [Test]
        public void Buy_StashFull_Rejected()
        {
            var (run, inv, shop) = New();
            shop.Open(1, true);
            for (int i = 0; i < 4; i++) inv.AddToStash(B.Item("mud-ball"));
            Assert.That(shop.Buy(0), Is.EqualTo(ShopResult.StashFull));
            Assert.That(run.Coins, Is.EqualTo(18));
            Assert.That(shop.Cards[0].Sold, Is.False);
        }

        [Test]
        public void Buy_SoldCard_Rejected_NoCharge()
        {
            var (run, _, shop) = New();
            shop.Open(1, true);
            shop.Buy(0);
            Assert.That(shop.Buy(0), Is.EqualTo(ShopResult.AlreadySold));
            Assert.That(run.Coins, Is.EqualTo(12));
            Assert.That(shop.Buy(7), Is.EqualTo(ShopResult.InvalidCard));
        }

        [Test]
        public void Reroll_Costs2Then3Then4_ResetsOnOpen()
        {
            var (run, _, shop) = New();
            shop.Open(1, true);
            Assert.That(shop.RerollCost, Is.EqualTo(2));
            Assert.That(shop.Reroll(), Is.True);
            Assert.That(run.Coins, Is.EqualTo(16));
            Assert.That(shop.RerollCost, Is.EqualTo(3));
            shop.Reroll();
            Assert.That(run.Coins, Is.EqualTo(13));
            Assert.That(shop.RerollCost, Is.EqualTo(4));
            shop.Open(2, false);
            Assert.That(shop.RerollCost, Is.EqualTo(2));
        }

        [Test]
        public void Reroll_NotEnoughCoins_NoChange()
        {
            var (run, _, shop) = New();
            shop.Open(1, true);
            run.Coins = 1;
            var before = Ids(shop);
            Assert.That(shop.Reroll(), Is.False);
            Assert.That(Ids(shop), Is.EqualTo(before));
            Assert.That((run.Coins, shop.RerollCount), Is.EqualTo((1, 0)));
        }

        [Test]
        public void Reroll_ClearsSold()
        {
            var (_, _, shop) = New();
            shop.Open(1, true);
            shop.Buy(0);
            shop.Reroll();
            Assert.That(shop.Cards.All(c => !c.Sold), Is.True);
        }

        [Test]
        public void AntiAirGuarantee_Wave3_NoAntiAir_ThirdIsFrisbee()
        {
            for (uint seed = 1; seed <= 100; seed++)
            {
                var (_, _, shop) = New(seed);
                shop.Open(3, false);
                Assert.That(shop.Cards[2].Item.Id, Is.EqualTo("frisbee"), $"seed {seed}");
            }
        }

        [Test]
        public void AntiAirGuarantee_NotWhenKibbleInStash()
        {
            int forced = 0;
            for (uint seed = 1; seed <= 100; seed++)
            {
                var (_, inv, shop) = New(seed);
                inv.AddToStash(B.Item("kibble-bag"));
                shop.Open(3, false);
                if (shop.Cards[2].Item.Id == "frisbee") forced++;
            }
            Assert.That(forced, Is.LessThan(40), "only chance, not the guarantee");
        }

        [Test]
        public void AntiAirGuarantee_NotOnReroll()
        {
            int frisbee = 0;
            for (uint seed = 1; seed <= 100; seed++)
            {
                var (_, _, shop) = New(seed);
                shop.Open(3, false);
                shop.Reroll();
                if (shop.Cards[2].Item.Id == "frisbee") frisbee++;
            }
            Assert.That(frisbee, Is.LessThan(40));
        }

        [Test]
        public void ShopSeed_IndependentOfCombat()
        {
            var (_, _, a) = New(7);
            a.Open(1, true);
            a.Open(2, false);
            var (run, _, b) = New(7);
            b.Open(1, true);
            var sim = new CombatSim(B, run, B.Waves[0], 999);
            for (int i = 0; i < 300; i++) sim.Tick();
            b.Open(2, false);
            Assert.That(Ids(b), Is.EqualTo(Ids(a)));
        }

        [Test]
        public void Changed_FiresOnBuyRerollOpen()
        {
            var (_, _, shop) = New();
            int n = 0;
            shop.Changed += () => n++;
            shop.Open(1, true);
            shop.Buy(0);
            shop.Reroll();
            Assert.That(n, Is.EqualTo(3));
        }
    }
}
