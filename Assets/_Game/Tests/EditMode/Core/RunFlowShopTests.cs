using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class RunFlowShopTests
    {
        static readonly BalanceDef B = GdV1.Build();

        static BalanceDef WithWave1(string codes) =>
            new BalanceDef(B.Version, B.Items, B.Enemies, new[] { new WaveDef(1, codes) }.Concat(B.Waves.Skip(1)), B.Economy, B.Combat, B.Shop);

        static RunFlow Strong(BalanceDef b = null)
        {
            var flow = new RunFlow(b ?? B, 5);
            flow.Run.Hp = 100000;
            flow.Run.Bag.Remove(flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid);
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("frisbee"), 4), new Cell(0, 2));
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("kibble-bag"), 4), new Cell(2, 0));
            return flow;
        }

        static void Play(RunFlow flow)
        {
            Assert.That(flow.StartBattle(), Is.True);
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
        }

        static char[] Codes(RunFlow f) => f.NewThreats.Select(e => e.Code).ToArray();

        [Test]
        public void NewRun_OpensFirstShop()
        {
            var flow = new RunFlow(B, 1);
            Assert.That(flow.Shop.Wave, Is.EqualTo(1));
            Assert.That(flow.Shop.Cards.Select(c => c.Item.Id), Is.EqualTo(new[] { "tennis-ball", "bone-biscuit", "frisbee" }));
            Assert.That(flow.LastSummary.HasValue, Is.False);
        }

        [Test]
        public void AfterWave_ShopReopens_RerollReset()
        {
            var flow = Strong();
            flow.Shop.Reroll();
            Play(flow);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(flow.Shop.Wave, Is.EqualTo(2));
            Assert.That(flow.Shop.RerollCount, Is.EqualTo(0));
        }

        [Test]
        public void AntiAirWarning_OnlyBagCounts()
        {
            var flow = new RunFlow(WithWave1("BAB"), 1);
            Assert.That(flow.NeedsAntiAirWarning, Is.True);
            var kibble = flow.Inventory.AddToStash(B.Item("kibble-bag"));
            Assert.That(flow.NeedsAntiAirWarning, Is.True, "stash does not fight");
            Assert.That(flow.Inventory.MoveToBag(kibble.Uid, new Cell(2, 2)).Ok, Is.True);
            Assert.That(flow.NeedsAntiAirWarning, Is.False);
        }

        [Test]
        public void NoWarning_WhenNoFlyers()
        {
            Assert.That(new RunFlow(B, 1).NeedsAntiAirWarning, Is.False);
        }

        [Test]
        public void NewThreats_ByWave()
        {
            var flow = Strong();
            Assert.That(Codes(flow), Is.EqualTo(new[] { 'B', 'R' }));
            Play(flow);
            Assert.That(Codes(flow), Is.EqualTo(new[] { 'M' }));
            Play(flow);
            Assert.That(Codes(flow), Is.EqualTo(new[] { 'C', 'Q', 'A' }));
            Play(flow);
            Assert.That(Codes(flow), Is.EqualTo(new[] { 'T', 'O', 'F', 'P' })); // the raw GD balance (Levels.Build hides the fish)
            Play(flow);
            Assert.That(Codes(flow), Is.EqualTo(new[] { 'I', 'K' }));
        }

        [Test]
        public void Summary_AfterWave1_Reward14()
        {
            var flow = Strong();
            Play(flow);
            Assert.That(flow.LastSummary.Value.Wave, Is.EqualTo(1));
            Assert.That(flow.LastSummary.Value.Reward, Is.EqualTo(14));
            Assert.That(flow.LastSummary.Value.Penalty, Is.EqualTo(0));
        }

        [Test]
        public void Summary_PenaltyIsActualCoinsLost()
        {
            var flow = new RunFlow(WithWave1("QQQQQQ"), 1);
            foreach (var uid in flow.Run.Bag.Items.Select(i => i.Uid).ToList()) flow.Inventory.Sell(uid);
            flow.Inventory.MoveToBag(flow.Run.Stash.Get(0).Uid, new Cell(0, 0));
            flow.Run.Hp = 1000;
            Play(flow);
            Assert.That(flow.LastSummary.Value.Reward, Is.EqualTo(0));
            Assert.That(flow.LastSummary.Value.Penalty, Is.EqualTo(14), "18 nominal, but only 14 could be taken");
        }
    }
}
