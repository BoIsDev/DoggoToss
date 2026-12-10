using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M22 (step 4): the app opens on Home (Flow mockup "option A"); PLAY / CONTINUE, LEVELS, SETTINGS, HOME buttons in game.</summary>
    public class HomeTests
    {
        RunScreen _run;
        Bootstrap _boot;
        HomeScreen Home => _run.Home;

        IEnumerator Launch()
        {
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Bootstrap.ShowHomeOnLaunch = true;
            yield return Launch();
        }

        [TearDown]
        public void TearDown()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            SettingsTests.ClearPrefs();
        }

        [UnityTest]
        public IEnumerator App_OpensOnHome_PlayStartsTheRun()
        {
            Assert.That(Home.IsShown, Is.True);
            Assert.That(Home.PlayLabel, Is.EqualTo("PLAY"));
            Assert.That(Home.LevelLabel, Is.EqualTo("LEVEL 1"));
            Assert.That(Home.StarsLabel, Is.EqualTo("0/15"));
            Assert.That(Home.transform.GetSiblingIndex(), Is.EqualTo(Home.transform.parent.childCount - 1), "above the run");
            Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.False);
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
        }

        [UnityTest]
        public IEnumerator SavedRun_ShowsContinue_WithItsWave()
        {
            var flow = new RunFlow(Levels.Build(GdV1.Build(), 1), 99);
            flow.StartBattle();
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare));
            PlayerPrefs.SetString(Bootstrap.RunKey, RunSnapshot.Capture(flow, 1));
            yield return Launch();
            Assert.That(Home.PlayLabel, Is.EqualTo("CONTINUE"));
            Assert.That(Home.LevelLabel, Is.EqualTo("LEVEL 1 · WAVE 2"));
        }

        [UnityTest]
        public IEnumerator Levels_OpensTheMap_AChoiceStartsThatLevel()
        {
            _boot.Settings.Unlock(2);
            Home.LevelsButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.True);
            Assert.That(_run.LevelMap.transform.GetSiblingIndex(), Is.GreaterThan(Home.transform.GetSiblingIndex()), "over Home");
            _run.LevelMap.Card(2).onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(Home.IsShown, Is.False, "straight into the chosen level");
        }

        [UnityTest]
        public IEnumerator Settings_OpensOverHome()
        {
            Home.SettingsButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Settings.gameObject.activeSelf, Is.True);
            Assert.That(_run.Settings.transform.GetSiblingIndex(), Is.GreaterThan(Home.transform.GetSiblingIndex()));
            _run.Settings.CloseButton.onClick.Invoke();
            Assert.That(Home.IsShown, Is.True);
        }

        [UnityTest]
        public IEnumerator HomeFromPause_KeepsTheBattlePaused_ContinueReturns()
        {
            Home.PlayButton.onClick.Invoke();
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            _run.Settings.HomeButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.True);
            Assert.That(_run.Paused, Is.True, "nothing moves behind Home");
            Assert.That(Home.PlayLabel, Is.EqualTo("CONTINUE"));
            Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.False);
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Battle), "the same battle, still paused");
            Assert.That(_run.Paused, Is.True);
        }

        [UnityTest]
        public IEnumerator HomeFromTheResult_PlayStartsTheNextLevel()
        {
            Home.PlayButton.onClick.Invoke();
            _boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(0.9f);
            _run.Result.HomeButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.True);
            Assert.That(Home.PlayLabel, Is.EqualTo("PLAY"));
            Assert.That(Home.LevelLabel, Is.EqualTo("LEVEL 2"), "the win opened level 2");
            Assert.That(Home.StarsLabel, Does.Not.StartWith("0/"));
            Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(_run.Result.gameObject.activeSelf, Is.False, "the result popup is gone");
        }

        [UnityTest]
        public IEnumerator HomeTexts_Fit()
        {
            yield return null;
            foreach (var t in Home.GetComponentsInChildren<Text>())
            {
                if (string.IsNullOrEmpty(t.text) || t.horizontalOverflow == HorizontalWrapMode.Wrap) continue;
                Assert.That(t.preferredWidth, Is.LessThanOrEqualTo(t.rectTransform.rect.width + 1f), $"'{t.text}' fits");
            }
        }
    }
}
