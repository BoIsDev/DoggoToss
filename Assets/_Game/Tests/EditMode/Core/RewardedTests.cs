using System.Linq;
using DoggoToss.Core;
using DoggoToss.Tests.Balance;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    /// <summary>M37 (step 6): the rules behind the two rewarded ads — revive once per run, a free reroll once per wave when broke.</summary>
    public class RewardedTests
    {
        static BalanceDef L(int level) => Levels.Build(GdV1.Build(), level);

        static RunFlow LostOnWave1()
        {
            var f = new RunFlow(L(1), 3);
            foreach (var uid in f.Run.Bag.Items.Select(i => i.Uid).ToList()) f.Inventory.Sell(uid);
            f.Inventory.MoveToBag(f.Run.Stash.Get(0).Uid, new Cell(0, 0));
            f.Run.Hp = 1;
            Assert.That(f.StartBattle(), Is.True);
            for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++) f.Tick();
            Assert.That(f.Phase, Is.EqualTo(RunPhase.Defeat));
            return f;
        }

        [Test]
        public void Revive_OncePerRun_SameWaveAtHalfHp_BagAndShopKept()
        {
            var f = LostOnWave1();
            string bag = string.Join(",", f.Run.Bag.Items.Select(i => i.Def.Id));
            string shop = string.Join(",", f.Shop.Cards.Select(c => c.Item.Id + c.Sold));
            int coins = f.Run.Coins;
            Assert.That(f.CanRevive, Is.True);
            Assert.That(f.Revive(), Is.True);
            Assert.That(f.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(f.Wave, Is.EqualTo(1));
            Assert.That(f.Run.Hp, Is.EqualTo(f.Run.MaxHp / 2));
            Assert.That(f.Run.Coins, Is.EqualTo(coins));
            Assert.That(string.Join(",", f.Run.Bag.Items.Select(i => i.Def.Id)), Is.EqualTo(bag));
            Assert.That(string.Join(",", f.Shop.Cards.Select(c => c.Item.Id + c.Sold)), Is.EqualTo(shop));
            Assert.That(f.Revived, Is.True);

            f.Run.Hp = 1;
            Assert.That(f.StartBattle(), Is.True);
            for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++) f.Tick();
            Assume.That(f.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(f.CanRevive, Is.False, "once per run");
            Assert.That(f.Revive(), Is.False);
        }

        [Test]
        public void Revive_OnlyAfterADefeat()
        {
            var f = new RunFlow(L(1), 3);
            Assert.That(f.CanRevive, Is.False);
            Assert.That(f.Revive(), Is.False);
            f.DebugFinish(won: true);
            Assert.That(f.CanRevive, Is.False, "not after a win");
        }

        [Test]
        public void Revived_SurvivesASaveAndRestore()
        {
            var f = LostOnWave1();
            f.Revive();
            var back = RunSnapshot.Restore(RunSnapshot.Capture(f, 1), L, 1, out _, out _);
            Assert.That(back, Is.Not.Null);
            Assert.That(back.Revived, Is.True, "closing the app does not give a second revive");
            var fresh = RunSnapshot.Restore(RunSnapshot.Capture(new RunFlow(L(1), 9), 1), L, 1, out _, out _);
            Assert.That(fresh.Revived, Is.False);
        }

        // M55 (user): the broke player's ad pays enough coins for the dearest card on sale (a free reroll was useless with no coins).
        [Test]
        public void AdCoins_OnlyWhenBroke_OncePerWave_PayTheDearestCardOnSale()
        {
            var f = new RunFlow(L(1), 5);
            f.Run.Coins = 50;
            Assert.That(f.Shop.CanAdCoins, Is.False, "can pay: no ad offered");
            f.Run.Coins = 0;
            Assert.That(f.Shop.CanAdCoins, Is.True);
            int dearest = f.Shop.Cards.Where(c => !c.Sold).Max(c => c.Price);
            Assert.That(f.Shop.AdCoins, Is.EqualTo(dearest));
            string before = string.Join(",", f.Shop.Cards.Select(c => c.Item.Id));
            int cost = f.Shop.RerollCost;
            Assert.That(f.Shop.ClaimAdCoins(), Is.EqualTo(dearest));
            Assert.That(f.Run.Coins, Is.EqualTo(dearest));
            Assert.That(string.Join(",", f.Shop.Cards.Select(c => c.Item.Id)), Is.EqualTo(before), "the cards stay: now one can be bought");
            int card = Enumerable.Range(0, f.Shop.Cards.Count).First(i => f.Shop.Cards[i].Price == dearest);
            Assert.That(f.Shop.Buy(card), Is.EqualTo(ShopResult.Ok), "enough for the dearest card");
            Assert.That(f.Shop.RerollCost, Is.EqualTo(cost), "the paid ladder is not touched");
            f.Run.Coins = 0;
            Assert.That(f.Shop.CanAdCoins, Is.False, "once per wave");
            Assert.That(f.Shop.ClaimAdCoins(), Is.Zero);
            var back = RunSnapshot.Restore(RunSnapshot.Capture(f, 1), L, 1, out _, out _);
            Assert.That(back, Is.Not.Null);
            Assert.That(back.Shop.CanAdCoins, Is.False, "the save keeps it used");
            f.Shop.Open(2, firstShop: false);
            Assert.That(f.Shop.CanAdCoins, Is.True, "a new wave, a new one");
        }

        [Test]
        public void AdCoins_SkipSoldCards_AllSoldPaysTheDearestCard()
        {
            var f = new RunFlow(L(1), 5);
            f.Run.Coins = 999;
            var prices = f.Shop.Cards.Select(c => c.Price).ToArray();
            int dear = System.Array.IndexOf(prices, prices.Max());
            f.Shop.Buy(dear);
            int restMax = Enumerable.Range(0, prices.Length).Where(i => i != dear).Max(i => prices[i]);
            Assert.That(f.Shop.AdCoins, Is.EqualTo(restMax), "a sold card does not count");
            for (int i = 0; i < prices.Length; i++) f.Shop.Buy(i);
            Assert.That(f.Shop.AdCoins, Is.EqualTo(prices.Max()), "all sold: the dearest card");
        }

        [Test]
        public void V2Saves_StillLoad_NotRevived()
        {
            string v4 = RunSnapshot.Capture(new RunFlow(L(1), 11), 1);
            Assert.That(v4, Does.StartWith("v4|"));
            var parts = v4.Split('|');
            // M44: v4 cards carry a level (id,sold,level); a v2 save had id,sold.
            parts[12] = string.Join(";", parts[12].Split(';').Select(c => string.Join(",", c.Split(',').Take(2))));
            string v2 = "v2|" + string.Join("|", parts.Skip(1).Take(15));
            var back = RunSnapshot.Restore(v2, L, 1, out _, out _);
            Assert.That(back, Is.Not.Null);
            Assert.That(back.Revived, Is.False);
            Assert.That(back.Shop.CanAdCoins, Is.EqualTo(back.Run.Coins < back.Shop.RerollCost));
        }

        // Review M37: the lost battle's kills and leaks do not count twice after a revive.
        [Test]
        public void Revive_PutsBackTheKillsAndLeaksOfTheLostBattle()
        {
            var f = new RunFlow(L(1), 3);
            int k0 = f.Kills, l0 = f.Leaks;
            foreach (var uid in f.Run.Bag.Items.Select(i => i.Uid).ToList()) f.Inventory.Sell(uid);
            f.Inventory.MoveToBag(f.Run.Stash.Get(0).Uid, new Cell(0, 0));
            f.Run.Hp = 1;
            f.StartBattle();
            for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++) f.Tick();
            Assume.That(f.Leaks, Is.GreaterThan(l0));
            f.Revive();
            Assert.That(f.Kills, Is.EqualTo(k0));
            Assert.That(f.Leaks, Is.EqualTo(l0));
        }

        // Review M37: the app closed on the defeat (or killed during the ad) comes back to that defeat, offer intact —
        // never to a free retry of the battle, never to a lost run.
        [Test]
        public void DefeatMark_ComesBackAsTheDefeat_WithTheReviveOffer()
        {
            var f = new RunFlow(L(1), 3);
            string prep = RunSnapshot.Capture(f, 1);
            string lost = RunSnapshot.MarkDefeat(prep);
            Assert.That(lost, Is.Not.EqualTo(prep));
            Assert.That(RunSnapshot.MarkDefeat(RunSnapshot.MarkBattle(prep)), Is.EqualTo(lost), "the battle mark becomes the defeat mark");
            var back = RunSnapshot.Restore(lost, L, 1, out _, out bool inBattle);
            Assert.That(back, Is.Not.Null);
            Assert.That(inBattle, Is.False);
            Assert.That(back.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(back.CanRevive, Is.True);
            Assert.That(back.Revive(), Is.True);
            Assert.That(back.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(back.Run.Hp, Is.EqualTo(back.Run.MaxHp / 2), "half HP, not the HP the battle started with");
        }
    }
}
