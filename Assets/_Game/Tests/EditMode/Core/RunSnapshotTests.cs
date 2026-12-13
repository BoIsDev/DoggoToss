using System.Linq;
using DoggoToss.Core;
using DoggoToss.Tests.Balance;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    /// <summary>M15: a run saved while preparing comes back exactly — and plays on exactly as the original would.</summary>
    public class RunSnapshotTests
    {
        static readonly BalanceDef Gd = GdV1.Build();
        static BalanceDef ForLevel(int level) => Levels.Build(Gd, level);

        static string Describe(RunFlow f) =>
            $"wave {f.Wave} hp {f.Run.Hp} coins {f.Run.Coins} reroll {f.Shop.RerollCost} " +
            "bag " + string.Join(",", f.Run.Bag.Items.OrderBy(i => i.Uid).Select(i =>
            {
                f.Run.Bag.TryGetAnchor(i.Uid, out var a);
                return $"{i.Uid}:{i.Def.Id}{i.Level}/{i.Invested}@{a.X},{a.Y}";
            })) +
            " stash " + string.Join(",", Enumerable.Range(0, Stash.Capacity).Select(s =>
            {
                var i = f.Run.Stash.Get(s);
                return i == null ? "-" : $"{i.Uid}:{i.Def.Id}{i.Level}/{i.Invested}";
            })) +
            " shop " + string.Join(",", f.Shop.Cards.Select(c => c.Item?.Id + (c.Level == 2 ? "²" : "") + (c.Sold ? "*" : ""))) +
            $" kit {f.KitIndex}{(f.KitPending ? "?" : "")}";

        // ---- M44: save v4 keeps the start kit and level-2 cards ----

        [Test]
        public void V4_RoundTrip_KitAndLevel2Card()
        {
            var f = new RunFlow(ForLevel(3), 4040);
            Assert.That(f.ChooseKit(1), Is.True);
            f.Run.Coins = 500;
            for (int w = 0; w < 2; w++) { BuyerBot.Prepare(f); f.Run.Coins = 500; PlayBattle(f); }
            Assert.That(f.Phase, Is.EqualTo(RunPhase.Prepare));
            for (int i = 0; i < 300 && !f.Shop.Cards.Any(c => c.Level == 2); i++) f.Shop.Reroll();
            int deal = f.Shop.Cards.ToList().FindIndex(c => c.Level == 2);
            Assert.That(deal, Is.GreaterThanOrEqualTo(0));
            string data = RunSnapshot.Capture(f, 3);
            Assert.That(data, Does.StartWith("v4|3|"));
            var back = RunSnapshot.Restore(data, ForLevel, 3, out int level, out _);
            Assert.That(back, Is.Not.Null);
            Assert.That(level, Is.EqualTo(3));
            Assert.That(Describe(back), Is.EqualTo(Describe(f)));
            Assert.That(back.Shop.Cards[deal].Price, Is.EqualTo(f.Shop.Cards[deal].Price));
            Assert.That(RunSnapshot.Capture(back, 3), Is.EqualTo(data));
        }

        [Test]
        public void V4_PendingKit_RestoresPending_EmptyBag()
        {
            var f = new RunFlow(ForLevel(2), 9);
            string data = RunSnapshot.Capture(f, 2);
            Assert.That(data, Does.EndWith("|-1"));
            var back = RunSnapshot.Restore(data, ForLevel, 2, out _, out _);
            Assert.That(back, Is.Not.Null);
            Assert.That(back.KitPending, Is.True);
            Assert.That(back.Run.Bag.Items, Is.Empty);
            Assert.That(back.Shop.Cards.All(c => c.Item == null));
            Assert.That(back.ChooseKit(0), Is.True, "the choice is still open");
            Assert.That(back.Shop.Cards.All(c => c.Item != null));
        }

        [Test]
        public void V3Save_OnLevel3_LoadsAsClassic_NotPending()
        {
            const string v3 = "v3|3|1|100|18|5|4|1|0|1234|1,bone-boomerang,1,9,0,0;2,tennis-ball,1,6,2,0|0,3,water-balloon,1,9|tennis-ball,0;frisbee,0;fish-toy,1|0|0||0|0";
            var back = RunSnapshot.Restore(v3, ForLevel, 3, out int level, out _);
            Assert.That(back, Is.Not.Null);
            Assert.That(level, Is.EqualTo(3));
            Assert.That(back.KitPending, Is.False, "no popup in the middle of an old run");
            Assert.That(back.KitIndex, Is.EqualTo(2), "Classic");
            Assert.That(back.Shop.Cards.All(c => c.Level == 1));
            Assert.That(back.Shop.Cards[2].Sold, Is.True);
        }

        [Test]
        public void V4_BadKit_IsIgnored()
        {
            string pending = RunSnapshot.Capture(new RunFlow(ForLevel(2), 9), 2);
            string Kit(string s, string k) => s.Substring(0, s.LastIndexOf('|') + 1) + k;
            Assert.That(RunSnapshot.Restore(Kit(pending, "3"), ForLevel, 2, out _, out _), Is.Null, "no such kit");
            Assert.That(RunSnapshot.Restore(Kit(pending, "0"), ForLevel, 2, out _, out _), Is.Null, "a chosen kit with an empty shop");
            string l1 = RunSnapshot.Capture(new RunFlow(ForLevel(1), 9), 1);
            Assert.That(RunSnapshot.Restore(Kit(l1, "0"), ForLevel, 1, out _, out _), Is.Null, "level 1 has no kits");
            Assert.That(RunSnapshot.Restore(Kit(l1, "-1"), ForLevel, 1, out _, out _), Is.Not.Null);
            var chosen = new RunFlow(ForLevel(2), 9);
            chosen.ChooseKit(0);
            Assert.That(RunSnapshot.Restore(Kit(RunSnapshot.Capture(chosen, 2), "-1"), ForLevel, 2, out _, out _), Is.Null,
                "pending with a full bag");
            string badLevel = RunSnapshot.Capture(chosen, 2).Replace(",0,1;", ",0,7;");
            Assert.That(RunSnapshot.Restore(badLevel, ForLevel, 2, out _, out _), Is.Null, "card level out of range");
            int at = l1.IndexOf(",0,1;");
            Assert.That(at, Is.GreaterThan(0));
            string l1Deal = l1.Substring(0, at) + ",0,2;" + l1.Substring(at + 5);
            Assert.That(RunSnapshot.Restore(l1Deal, ForLevel, 1, out _, out _), Is.Null, "no level-2 deals on level 1");
        }

        static void PlayBattle(RunFlow f)
        {
            Assert.That(f.StartBattle(), Is.True);
            for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++) f.Tick();
        }

        [Test]
        public void RoundTrip_AfterBuyRerollAndMoves_IsIdentical()
        {
            var f = new RunFlow(ForLevel(2), 777);
            Assert.That(f.ChooseKit(2), Is.True, "M44: the Classic kit (the GD start)");
            Assert.That(f.Shop.Buy(0), Is.EqualTo(ShopResult.Ok));
            f.Shop.Reroll();
            var water = f.Run.Stash.Get(0);
            Assert.That(f.Inventory.MoveToBag(water.Uid, new Cell(0, 2)).Ok, Is.True);
            string data = RunSnapshot.Capture(f, level: 2);
            Assert.That(data, Is.Not.Null.And.Not.Empty);

            var back = RunSnapshot.Restore(data, ForLevel, unlockedLevel: 2, out int level, out bool inBattle);
            Assert.That(inBattle, Is.False);
            Assert.That(back, Is.Not.Null);
            Assert.That(level, Is.EqualTo(2));
            Assert.That(Describe(back), Is.EqualTo(Describe(f)));
            Assert.That(back.Phase, Is.EqualTo(RunPhase.Prepare));

            // Same shop RNG and uid counter: the next reroll and the next purchase match too.
            f.Shop.Reroll(); back.Shop.Reroll();
            Assert.That(Describe(back), Is.EqualTo(Describe(f)));
            Assert.That(f.Shop.Buy(1), Is.EqualTo(back.Shop.Buy(1)));
            Assert.That(Describe(back), Is.EqualTo(Describe(f)));
        }

        [Test]
        public void RestoredMidRun_PlaysOnExactlyLikeTheOriginal()
        {
            var f = new RunFlow(ForLevel(1), 4242);
            BuyerBot.Prepare(f);
            PlayBattle(f);
            Assert.That(f.Phase, Is.EqualTo(RunPhase.Prepare), "wave 1 cleared");
            Assert.That(f.Wave, Is.EqualTo(2));
            var back = RunSnapshot.Restore(RunSnapshot.Capture(f, 1), ForLevel, 1, out _, out _);
            Assert.That(Describe(back), Is.EqualTo(Describe(f)));

            foreach (var run in new[] { f, back })
                while (run.Phase == RunPhase.Prepare)
                {
                    BuyerBot.Prepare(run);
                    PlayBattle(run);
                }
            Assert.That(back.Phase, Is.EqualTo(f.Phase));
            Assert.That(back.Wave, Is.EqualTo(f.Wave));
            Assert.That(back.Run.Hp, Is.EqualTo(f.Run.Hp));
            Assert.That(back.Run.Coins, Is.EqualTo(f.Run.Coins));
        }

        [Test]
        public void BattleMark_ResumesIntoThatBattle_NotItsPrepare()
        {
            var f = new RunFlow(ForLevel(1), 77);
            string prep = RunSnapshot.Capture(f, 1);
            string marked = RunSnapshot.MarkBattle(prep);
            Assert.That(marked, Is.Not.EqualTo(prep));
            Assert.That(RunSnapshot.MarkBattle(marked), Is.EqualTo(marked), "marking twice changes nothing");
            var back = RunSnapshot.Restore(marked, ForLevel, 1, out _, out bool inBattle);
            Assert.That(back, Is.Not.Null);
            Assert.That(inBattle, Is.True, "closing the app mid-battle is no undo: the same battle starts again");
            Assert.That(RunSnapshot.MarkBattle(null), Is.Null);
        }

        [Test]
        public void RunFlow_CountsKillsAndLeaks_AndTheSaveKeepsThemWithTheWaveSummary()
        {
            var f = new RunFlow(ForLevel(1), 4242);
            BuyerBot.Prepare(f);
            PlayBattle(f);
            Assert.That(f.Wave, Is.EqualTo(2));
            Assert.That(f.Kills + f.Leaks, Is.EqualTo(8), "wave 1 has 8 slimes and no summons");
            Assert.That(f.LastSummary.HasValue, Is.True);
            var back = RunSnapshot.Restore(RunSnapshot.Capture(f, 1), ForLevel, 1, out _, out _);
            Assert.That(back.Kills, Is.EqualTo(f.Kills));
            Assert.That(back.Leaks, Is.EqualTo(f.Leaks));
            Assert.That(back.LastSummary, Is.EqualTo(f.LastSummary), "the 'Wave 1 cleared' line survives a relaunch");
        }

        [Test]
        public void OldV1Saves_StillResume()
        {
            const string v1 = "v1|1|1|100|18|5|4|1|0|1234|1,bone-boomerang,1,7,0,0;2,tennis-ball,1,6,2,0|0,3,water-balloon,1,8|tennis-ball,0;bone-boomerang,0;frisbee,0";
            var back = RunSnapshot.Restore(v1, ForLevel, 1, out int level, out _);
            Assert.That(back, Is.Not.Null, "a save from yesterday's build");
            Assert.That(level, Is.EqualTo(1));
            Assert.That(back.Kills, Is.EqualTo(0));
            Assert.That(back.LastSummary.HasValue, Is.False);
        }

        [Test]
        public void OnlyPrepareIsSaved()
        {
            var f = new RunFlow(ForLevel(1), 1);
            f.StartBattle();
            Assert.That(RunSnapshot.Capture(f, 1), Is.Null, "battles replay from their Prepare");
            f.DebugFinish(won: false);
            Assert.That(RunSnapshot.Capture(f, 1), Is.Null, "a finished run has nothing to resume");
        }

        [Test]
        public void BadSaves_AreIgnored_NeverThrow()
        {
            string good = RunSnapshot.Capture(new RunFlow(ForLevel(1), 5), 1);
            Assert.That(RunSnapshot.Restore(good, ForLevel, 1, out _, out _), Is.Not.Null);
            var bad = new[]
            {
                null, "", "garbage", "v0" + good.Substring(2), good.Replace("tennis-ball", "laser-cannon"),
                good.Substring(0, good.Length / 2), good + "|extra|fields",
            };
            foreach (var s in bad)
                Assert.That(RunSnapshot.Restore(s, ForLevel, 1, out _, out _), Is.Null, s ?? "null");
            Assert.That(RunSnapshot.Restore(RunSnapshot.Capture(new RunFlow(ForLevel(3), 5), 3), ForLevel, unlockedLevel: 2, out _, out _),
                Is.Null, "a save for a level that is not open");
        }

        [Test]
        public void OverlappingOrOutOfBoundsItems_AreRejected()
        {
            var f = new RunFlow(ForLevel(1), 9);
            string good = RunSnapshot.Capture(f, 1);
            // The starter bone sits at 0,0 and the tennis ball at 2,0: move the ball onto the bone, then off the grid.
            f.Run.Bag.TryGetAnchor(f.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid, out var a);
            string onBone = good.Replace($"tennis-ball,1,{f.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Invested},{a.X},{a.Y}",
                $"tennis-ball,1,{f.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Invested},0,0");
            Assert.That(onBone, Is.Not.EqualTo(good), "the test edits the ball's place");
            Assert.That(RunSnapshot.Restore(onBone, ForLevel, 1, out _, out _), Is.Null);
            string offGrid = onBone.Replace($"tennis-ball,1,{f.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Invested},0,0",
                $"tennis-ball,1,{f.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Invested},9,9");
            Assert.That(RunSnapshot.Restore(offGrid, ForLevel, 1, out _, out _), Is.Null);
        }
    }
}
