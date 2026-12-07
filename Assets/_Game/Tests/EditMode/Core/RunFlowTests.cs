using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class RunFlowTests
    {
        static readonly BalanceDef B = GdV1.Build();

        static RunFlow StrongFlow()
        {
            var flow = new RunFlow(B, 5);
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("frisbee"), 4), new Cell(0, 2));
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("frisbee"), 4), new Cell(2, 2));
            flow.Run.Bag.Remove(flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid); // make room for anti-air
            flow.Run.Bag.Place(flow.Run.CreateItem(B.Item("kibble-bag"), 4), new Cell(2, 0));
            return flow;
        }

        static void PlayUntilNotBattle(RunFlow flow)
        {
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            Assert.That(flow.Phase, Is.Not.EqualTo(RunPhase.Battle), "battle did not end");
        }

        [Test]
        public void NewRun_StartsInPrepare_Wave1()
        {
            var flow = new RunFlow(B, 1);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(flow.Wave, Is.EqualTo(1));
            Assert.That(flow.WaveCount, Is.EqualTo(5));
            Assert.That(flow.CurrentWave.SpawnCodes, Is.EqualTo("BBRBRBRB"));
            Assert.That(flow.CanStartBattle, Is.True);
        }

        [Test]
        public void StartBattle_WithoutAttackItem_Refused()
        {
            var flow = new RunFlow(B, 1);
            foreach (var uid in flow.Run.Bag.Items.Select(i => i.Uid).ToList()) flow.Inventory.Sell(uid);
            Assert.That(flow.CanStartBattle, Is.False);
            Assert.That(flow.StartBattle(), Is.False);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare));
        }

        [Test]
        public void WaveCleared_AddsReward_NextPrepare()
        {
            var flow = StrongFlow();
            int changes = 0;
            flow.PhaseChanged += () => changes++;
            Assert.That(flow.StartBattle(), Is.True);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Battle));
            PlayUntilNotBattle(flow);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(flow.Wave, Is.EqualTo(2));
            Assert.That(flow.LastReward, Is.EqualTo(14));
            Assert.That(flow.Run.Coins, Is.EqualTo(18 + 14));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void LastWave_Cleared_IsVictory()
        {
            var flow = StrongFlow();
            flow.Run.Hp = 100000; // flow transitions only; whether a bag survives 5 waves is BalanceSmokeTests' job
            for (int w = 1; w <= 5; w++)
            {
                Assert.That(flow.StartBattle(), Is.True, $"wave {w}");
                PlayUntilNotBattle(flow);
            }
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Victory));
            Assert.That(flow.Run.Coins, Is.EqualTo(18 + 14 + 16 + 18 + 20), "no reward after wave 5");
            Assert.That(flow.StartBattle(), Is.False);
        }

        [Test]
        public void Defeat_WhenHpZero()
        {
            var flow = new RunFlow(B, 1);
            foreach (var uid in flow.Run.Bag.Items.Select(i => i.Uid).ToList()) flow.Inventory.Sell(uid);
            int water = flow.Run.Stash.Get(0).Uid;
            flow.Inventory.MoveToBag(water, new Cell(0, 0));
            flow.Run.Hp = 1;
            flow.StartBattle();
            PlayUntilNotBattle(flow);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Defeat));
        }

        [Test]
        public void Hp_And_Items_PersistAcrossWaves()
        {
            var flow = StrongFlow();
            flow.Run.Hp = 70;
            var uids = flow.Run.Bag.Items.Select(i => i.Uid).OrderBy(u => u).ToList();
            flow.StartBattle();
            PlayUntilNotBattle(flow);
            // HP carries over: no reset to 100; the starter Bone can heal at most 10 per wave.
            Assert.That(flow.Run.Hp, Is.InRange(70, 80));
            Assert.That(flow.Run.Bag.Items.Select(i => i.Uid).OrderBy(u => u), Is.EqualTo(uids));
        }

        [Test]
        public void CannotStartBattle_DuringBattle()
        {
            var flow = StrongFlow();
            flow.StartBattle();
            Assert.That(flow.CanStartBattle, Is.False);
            Assert.That(flow.StartBattle(), Is.False);
        }

        static BalanceDef WithWave1(string codes) =>
            new BalanceDef(B.Version, B.Items, B.Enemies, new[] { new WaveDef(1, codes) }.Concat(B.Waves.Skip(1)), B.Economy, B.Combat, B.Shop);

        [TestCase("QQ", 8, 6)]
        [TestCase("QQQQQQ", 0, 18)]
        public void Raccoon_Leak_ReducesReward_NotBelowZero(string codes, int reward, int penalty)
        {
            var flow = new RunFlow(WithWave1(codes), 1); // starter bag: Tennis + Bone; raccoons have 100 HP
            foreach (var uid in flow.Run.Bag.Items.Select(i => i.Uid).ToList()) flow.Inventory.Sell(uid);
            flow.Inventory.MoveToBag(flow.Run.Stash.Get(0).Uid, new Cell(0, 0)); // Water only: too weak to stop them
            flow.Run.Hp = 1000; // six raccoon leaks would otherwise end the run
            int coins = flow.Run.Coins;
            flow.StartBattle();
            PlayUntilNotBattle(flow);
            Assert.That(flow.LastPenalty, Is.EqualTo(penalty));
            Assert.That(flow.LastReward, Is.EqualTo(reward));
            Assert.That(flow.Run.Coins, Is.EqualTo(coins + reward));
        }

        [Test]
        public void WaveSeeds_DependOnRunSeed()
        {
            var a = StrongFlow();
            a.StartBattle();
            var b = new RunFlow(B, 6);
            b.Run.Bag.Place(b.Run.CreateItem(B.Item("frisbee"), 4), new Cell(0, 2));
            b.StartBattle();
            Assert.That(a.BattleSeed, Is.Not.EqualTo(b.BattleSeed));
        }
    }
}
