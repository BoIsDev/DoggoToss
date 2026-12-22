using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    /// <summary>M44: a run on levels 2–5 waits for its start kit; level 1 starts as the GD says.</summary>
    public class RunKitTests
    {
        static readonly BalanceDef Gd = GdV1.Build();
        static BalanceDef L(int level) => Levels.Build(Gd, level);

        static string[] BagIds(RunFlow f) => f.Run.Bag.Items.Select(i => i.Def.Id).OrderBy(s => s).ToArray();

        [Test]
        public void Level1_NotPending_GdStartAndFirstShop()
        {
            var f = new RunFlow(L(1), 7);
            Assert.That(f.KitPending, Is.False);
            Assert.That(f.KitIndex, Is.EqualTo(-1));
            Assert.That(BagIds(f), Is.EqualTo(new[] { "bone-boomerang", "tennis-ball" }));
            Assert.That(f.Run.Stash.Get(0).Def.Id, Is.EqualTo("water-balloon"));
            Assert.That(f.Shop.Cards.Select(c => c.Item.Id), Is.EqualTo(new[] { "tennis-ball", "bone-biscuit", "frisbee" }));
        }

        [Test]
        public void Level2_StartsPending_EmptyBagStashShop_BattleRefused()
        {
            var f = new RunFlow(L(2), 7);
            Assert.That(f.KitPending, Is.True);
            Assert.That(f.KitIndex, Is.EqualTo(-1));
            Assert.That(f.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(f.Wave, Is.EqualTo(1));
            Assert.That(f.Run.Bag.Items, Is.Empty);
            Assert.That(f.Run.Stash.Items, Is.Empty);
            Assert.That(f.Shop.Cards.All(c => c.Item == null), "no shop before the kit");
            Assert.That(f.CanStartBattle, Is.False);
            Assert.That(f.StartBattle(), Is.False);
            f.Run.Coins = 100;
            Assert.That(f.Shop.Reroll(), Is.False, "no reroll before the kit");
            f.Run.Coins = 0;
            Assert.That(f.Shop.ClaimAdCoins(), Is.Zero, "no ad coins before the kit");
            Assert.That(f.Run.Coins, Is.Zero);
            f.Run.Coins = 100;
            Assert.That(f.Shop.RerollCount, Is.EqualTo(0));
        }

        [Test]
        public void ChooseKit_PlacesExactlyTheKit_OpensWave1Shop_Once()
        {
            var f = new RunFlow(L(2), 7);
            int changes = 0;
            f.Inventory.Changed += () => changes++;
            Assert.That(f.ChooseKit(0), Is.True);
            Assert.That(f.KitPending, Is.False);
            Assert.That(f.KitIndex, Is.EqualTo(0));
            Assert.That(BagIds(f), Is.EqualTo(new[] { "bone-boomerang", "water-balloon" }));
            Assert.That(f.Run.Bag.TryGetAnchor(f.Run.Bag.Items.First(i => i.Def.Id == "water-balloon").Uid, out var at) && at.Equals(new Cell(0, 0)));
            Assert.That(f.Run.Stash.Get(0).Def.Id, Is.EqualTo("tennis-ball"));
            Assert.That(f.Run.Stash.Items.Count(), Is.EqualTo(1));
            Assert.That(f.Run.Coins, Is.EqualTo(18), "kits are free; start coins as the GD");
            Assert.That(f.Shop.Wave, Is.EqualTo(1));
            Assert.That(f.Shop.Cards.All(c => c.Item != null && !c.Sold));
            Assert.That(changes, Is.GreaterThan(0), "the screens hear about the new bag");
            Assert.That(f.CanStartBattle, Is.True);
            Assert.That(f.ChooseKit(1), Is.False, "once per run");
            Assert.That(BagIds(f), Is.EqualTo(new[] { "bone-boomerang", "water-balloon" }));
        }

        [Test]
        public void ChooseKit_OutOfRange_Refused_AndLevel1_Refused()
        {
            var f = new RunFlow(L(3), 7);
            Assert.That(f.ChooseKit(-1), Is.False);
            Assert.That(f.ChooseKit(3), Is.False);
            Assert.That(f.KitPending, Is.True);
            Assert.That(new RunFlow(L(1), 7).ChooseKit(0), Is.False);
        }

        [Test]
        public void EveryKitOfEveryLevel_CanBeChosen()
        {
            for (int level = 2; level <= Levels.Count; level++)
                for (int k = 0; k < 3; k++)
                {
                    var f = new RunFlow(L(level), (uint)(level * 10 + k));
                    Assert.That(f.ChooseKit(k), Is.True, $"L{level} kit {k}");
                    var kit = f.Balance.StartKits[k];
                    Assert.That(f.Run.Bag.Items.Count(), Is.EqualTo(kit.Bag.Count));
                    Assert.That(f.Run.Stash.Items.Count(), Is.EqualTo(kit.Stash.Count));
                }
        }
    }
}
