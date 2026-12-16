using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// M49 (user): leaving the game is a restart. No run is written to disk; a launch always opens Home on a fresh
    /// run of the current level (stars, unlocked levels and settings stay). Replaces M15's resume.
    /// </summary>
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
        public void TearDown()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            SettingsTests.ClearPrefs();
        }

        static string Wave2Save(bool lost)
        {
            var flow = new RunFlow(Levels.Build(Gd, 1), 31337);
            Assert.That(flow.StartBattle(), Is.True);
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare));
            var data = RunSnapshot.Capture(flow, 1);
            return lost ? RunSnapshot.MarkDefeat(data) : data;
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterALoss_OpensHomeOnAFreshRun()
        {
            Bootstrap.ShowHomeOnLaunch = true;
            PlayerPrefs.SetString(Bootstrap.RunKey, Wave2Save(lost: true)); // an older build's revivable defeat
            yield return Launch();
            var run = Object.FindFirstObjectByType<RunScreen>();
            Assert.That(run.Home.IsShown, Is.True, "Home, as on a first start");
            Assert.That(run.Home.PlayLabel, Is.EqualTo("PLAY"), "nothing to continue");
            Assert.That(Boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(Boot.Flow.Wave, Is.EqualTo(1), "a fresh run, not the lost one");
            Assert.That(run.Result.gameObject.activeSelf, Is.False, "no Defeat screen");
            Assert.That(PlayerPrefs.HasKey(Bootstrap.RunKey), Is.False, "the old save is gone");
        }

        [UnityTest]
        public IEnumerator Relaunch_MidRun_StartsFreshToo()
        {
            PlayerPrefs.SetString(Bootstrap.RunKey, RunSnapshot.MarkBattle(Wave2Save(lost: false)));
            yield return Launch();
            Assert.That(Boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare), "no battle restarts on launch");
            Assert.That(Boot.Flow.Wave, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Playing_WritesNoRunSave_ButKeepsStars()
        {
            yield return Launch();
            Assert.That(Boot.Flow.Shop.Buy(0), Is.EqualTo(ShopResult.Ok));
            Assert.That(Boot.Flow.StartBattle(), Is.True);
            yield return null;
            Assert.That(PlayerPrefs.HasKey(Bootstrap.RunKey), Is.False, "neither the shop nor a battle writes a run");
            Boot.Flow.Run.Hp = 100000;
            var run = Object.FindFirstObjectByType<RunScreen>();
            for (int w = 0; w < 10 && Boot.Flow.Phase != RunPhase.Victory; w++)
            {
                for (int i = 0; i < 60 * 240 && Boot.Flow.Phase == RunPhase.Battle; i++) run.StepTicks(1);
                if (Boot.Flow.Phase == RunPhase.Prepare) Boot.Flow.StartBattle();
            }
            Assert.That(Boot.Flow.Phase, Is.EqualTo(RunPhase.Victory));
            Assert.That(Boot.Settings.UnlockedLevel, Is.GreaterThanOrEqualTo(2), "progress outside the run is still saved");
            Assert.That(PlayerPrefs.HasKey(Bootstrap.RunKey), Is.False);
        }
    }
}
