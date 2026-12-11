using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M15: the run in progress is saved while preparing and comes back after a relaunch.</summary>
    public class RunSaveTests
    {
        static readonly BalanceDef Gd = GdV1.Build();

        IEnumerator Launch()
        {
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
        }

        static Bootstrap Boot => Object.FindFirstObjectByType<Bootstrap>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            yield return null;
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        [UnityTest]
        public IEnumerator FreshRun_IsSavedAtOnce_AndEveryPurchase()
        {
            yield return Launch();
            var saved = PlayerPrefs.GetString(Bootstrap.RunKey, "");
            Assert.That(saved, Does.StartWith("v3|1|1|"), "level 1, wave 1");
            Assert.That(Boot.Flow.Shop.Buy(0), Is.EqualTo(ShopResult.Ok));
            Assert.That(PlayerPrefs.GetString(Bootstrap.RunKey, ""), Is.Not.EqualTo(saved), "the purchase is in the save");
        }

        [UnityTest]
        public IEnumerator Relaunch_ResumesTheSavedRun_AtItsWave()
        {
            var flow = new RunFlow(Levels.Build(Gd, 1), 31337);
            Assert.That(flow.StartBattle(), Is.True);
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare), "the starter bag clears wave 1 (review: Assert, never a silent skip)");
            Assert.That(flow.Shop.Buy(flow.Shop.Cards.ToList().FindIndex(c => c.Item.Price <= flow.Run.Coins)), Is.EqualTo(ShopResult.Ok));
            PlayerPrefs.SetString(Bootstrap.RunKey, RunSnapshot.Capture(flow, 1));
            yield return Launch();
            Assert.That(Boot.Flow.Wave, Is.EqualTo(2));
            Assert.That(Boot.Flow.Run.Coins, Is.EqualTo(flow.Run.Coins));
            Assert.That(Boot.Flow.Run.Hp, Is.EqualTo(flow.Run.Hp));
            Assert.That(Boot.Flow.Run.Stash.Items.Select(i => i.Def.Id), Is.EqualTo(flow.Run.Stash.Items.Select(i => i.Def.Id)));
            Assert.That(Boot.Flow.Shop.Cards.Select(c => c.Sold), Is.EqualTo(flow.Shop.Cards.Select(c => c.Sold)));
            var run = Object.FindFirstObjectByType<RunScreen>();
            Assert.That(run.Hud.LevelLabel, Is.EqualTo("LEVEL 1"));
            Assert.That(run.RunKills, Is.EqualTo(flow.Kills), "M17: the result counts the waves before the relaunch too");
            Assert.That(run.RunLeaks, Is.EqualTo(flow.Leaks));
            Assert.That(run.SummaryText.text, Does.StartWith("Wave 1 cleared"), "M17: the summary line survives the relaunch");
            Assert.That(Object.FindFirstObjectByType<PrepareScreen>().ViewOf(Boot.Flow.Run.Stash.Items.First().Uid), Is.Not.Null, "the views show the restored items");
        }

        [UnityTest]
        public IEnumerator ClosedMidBattle_StartsThatSameBattleAgain_NoUndo()
        {
            yield return Launch();
            Boot.Flow.Shop.Buy(0);
            int coins = Boot.Flow.Run.Coins;
            Object.FindFirstObjectByType<RunScreen>().BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(Boot.Flow.Phase, Is.EqualTo(RunPhase.Battle));
            var bag = string.Join(",", Boot.Flow.Run.Bag.Items.Select(i => i.Def.Id + i.Level).OrderBy(x => x));
            yield return Launch(); // the OS (or the player) closed the app mid-battle
            Assert.That(Boot.Flow.Phase, Is.EqualTo(RunPhase.Battle), "no rearranging: the battle starts again at once");
            Assert.That(Boot.Flow.Wave, Is.EqualTo(1));
            Assert.That(Boot.Flow.Run.Coins, Is.EqualTo(coins));
            Assert.That(string.Join(",", Boot.Flow.Run.Bag.Items.Select(i => i.Def.Id + i.Level).OrderBy(x => x)), Is.EqualTo(bag));
        }

        [UnityTest]
        public IEnumerator FinishedRun_ClearsTheSave()
        {
            yield return Launch();
            Boot.Flow.DebugFinish(won: false);
            // M37: a defeat that can still be revived is kept — as that defeat, never as a free retry.
            Assert.That(PlayerPrefs.GetString(Bootstrap.RunKey, ""), Does.EndWith("|D"));
            yield return Launch();
            Assert.That(Boot.Flow.Phase, Is.EqualTo(RunPhase.Defeat), "a defeat cannot be resumed as a battle");
            Assert.That(Boot.Flow.Revive(), Is.True);
            Boot.Flow.DebugFinish(won: false);
            Assert.That(PlayerPrefs.HasKey(Bootstrap.RunKey), Is.False, "nothing left to offer: the defeat clears the save");
            yield return Launch();
            Assert.That(Boot.Flow.Wave, Is.EqualTo(1));
            Assert.That(Boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare), "a fresh run");
            Boot.Flow.DebugFinish(won: true);
            Assert.That(PlayerPrefs.HasKey(Bootstrap.RunKey), Is.False, "nor a win (no replaying the reward)");
        }

        [UnityTest]
        public IEnumerator SaveForALockedLevel_OrGarbage_StartsFresh()
        {
            PlayerPrefs.SetString(Bootstrap.RunKey, RunSnapshot.Capture(new RunFlow(Levels.Build(Gd, 4), 3), 4));
            yield return Launch();
            Assert.That(Boot.Level, Is.EqualTo(1));
            Assert.That(PlayerPrefs.GetString(Bootstrap.RunKey, ""), Does.StartWith("v3|1|1|"), "replaced by the fresh run");
            PlayerPrefs.SetString(Bootstrap.RunKey, "v1|garbage");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("run save ignored"));
            yield return Launch();
            Assert.That(PlayerPrefs.GetString(Bootstrap.RunKey + ".bad", ""), Is.EqualTo("v1|garbage"), "kept for diagnosis");
            Assert.That(Boot.Flow, Is.Not.Null);
            Assert.That(Boot.Flow.Wave, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Restart_ReplacesTheSave()
        {
            yield return Launch();
            Boot.Flow.Shop.Buy(0);
            var run = Object.FindFirstObjectByType<RunScreen>();
            run.BattleButton.onClick.Invoke();
            yield return null;
            run.Paused = true;
            run.Settings.RestartButton.onClick.Invoke();
            yield return null;
            var fresh = RunSnapshot.Restore(PlayerPrefs.GetString(Bootstrap.RunKey, ""), l => Levels.Build(Gd, l), 1, out _, out bool inBattle);
            Assert.That(inBattle, Is.False);
            Assert.That(fresh, Is.Not.Null);
            Assert.That(fresh.Run.Coins, Is.EqualTo(Gd.Economy.StartCoins), "the new run, not the old one");
        }
    }
}
