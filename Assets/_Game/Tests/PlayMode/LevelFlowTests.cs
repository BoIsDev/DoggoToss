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
    /// <summary>M8: winning unlocks the next level, Next level plays it, Settings picks unlocked levels, the HUD names it.</summary>
    public class LevelFlowTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        [UnityTest]
        public IEnumerator FreshPlayer_StartsAtLevel1_TheGdRun()
        {
            Assert.That(_boot.Level, Is.EqualTo(1));
            Assert.That(_screen.Hud.LevelLabel, Is.EqualTo("LEVEL 1"));
            Assert.That(_boot.Flow.Balance.Waves.Select(w => w.SpawnCodes), Is.EqualTo(GdV1.Build().Waves.Select(w => w.SpawnCodes)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Victory_UnlocksNext_AndNextLevelPlaysIt()
        {
            _boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(_boot.Settings.UnlockedLevel, Is.EqualTo(2));
            Assert.That(_run.Result.PlayLabel, Is.EqualTo("Next level"));
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(_screen.Hud.LevelLabel, Is.EqualTo("LEVEL 2"));
            var expected = Levels.Build(GdV1.Build(), 2).Waves;
            Assert.That(_boot.Flow.Balance.Waves.Select(w => w.SpawnCodes), Is.EqualTo(expected.Select(w => w.SpawnCodes)));
        }

        [UnityTest]
        public IEnumerator Defeat_TryAgain_KeepsTheLevel_AndUnlocksNothing()
        {
            _boot.Flow.DebugFinish(won: false);
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(_run.Result.PlayLabel, Is.EqualTo("Try again"));
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(1));
            Assert.That(_boot.Settings.UnlockedLevel, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Settings_PicksOnlyUnlockedLevels_AndPlaysThem()
        {
            _boot.Settings.Unlock(3);
            _screen.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            var s = _run.Settings;
            Assert.That(s.LevelLabel, Is.EqualTo("Level 1"));
            for (int i = 0; i < 5; i++) s.LevelUp.onClick.Invoke();
            Assert.That(s.LevelLabel, Is.EqualTo("Level 3"), "stops at the last unlocked level");
            s.LevelDown.onClick.Invoke();
            Assert.That(s.LevelLabel, Is.EqualTo("Level 2"));
            s.PlayLevel.onClick.Invoke();
            yield return null;
            Assert.That(s.gameObject.activeSelf, Is.False);
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(_screen.Hud.LevelLabel, Is.EqualTo("LEVEL 2"));
        }

        [UnityTest]
        public IEnumerator LastLevel_Victory_OffersPlayAgain()
        {
            _boot.Settings.Unlock(Levels.Count);
            _boot.Settings.Level = Levels.Count;
            _boot.NewRun();
            yield return null;
            _boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(_run.Result.PlayLabel, Is.EqualTo("Play again"));
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(Levels.Count));
        }
    }
}
