using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M29: the last pieces of step 4 — Android back and the map path on wide screens (music and splash left for later).</summary>
    public class Step4FinishTests
    {
        RunScreen _run;
        Bootstrap _boot;

        IEnumerator Launch(bool home)
        {
            Bootstrap.ShowHomeOnLaunch = home;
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
            yield return Launch(home: true);
        }

        [TearDown]
        public void TearDown()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            SettingsTests.ClearPrefs();
        }

        [UnityTest]
        public IEnumerator Back_ClosesTheTopLayer_ThenAsksToQuit()
        {
            _run.Home.LevelsButton.onClick.Invoke();
            yield return null;
            _run.Back();
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.False, "back closes the map");
            Assert.That(_run.Home.IsShown, Is.True);
            _run.Back();
            Assert.That(_run.QuitPopup.IsShown, Is.True, "back on Home asks before quitting");
            _run.Back();
            Assert.That(_run.QuitPopup.IsShown, Is.False, "back again cancels");
            _run.Home.PlayButton.onClick.Invoke();
            _run.Back();
            Assert.That(_run.WavePanel.Expanded, Is.False, "the wave popup folds first");
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.1f);
            _run.Back();
            Assert.That(_run.Home.IsShown, Is.True, "preparing: back goes Home");
            _run.Home.PlayButton.onClick.Invoke();
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Back();
            Assert.That(_run.Paused, Is.True, "in battle: back pauses");
            Assert.That(_run.Settings.gameObject.activeSelf, Is.True);
            _run.Back();
            Assert.That(_run.Paused, Is.False, "back again resumes");
        }

        [UnityTest]
        public IEnumerator Map_WideScreen_NodesStayOnThePathArt()
        {
            _run.LevelMap.Show();
            yield return null;
            for (int level = 1; level <= Levels.Count; level++)
                Assert.That(_run.LevelMap.OffPathBy(level), Is.LessThan(0.06f), $"L{level} on the dirt (fraction of the art width)");
        }
    }
}
