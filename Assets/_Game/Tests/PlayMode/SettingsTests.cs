using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    public class SettingsTests
    {
        Bootstrap _boot;

        /// <summary>Known settings before a scene loads (defaults; tutorial already seen unless a test wants it).</summary>
        public static void ResetPrefs(bool tutorialDone)
        {
            ClearPrefs();
            PlayerPrefs.SetInt(GameSettings.AgeKey, (int)AgeGroup.Adult); // M64: answered long ago
            if (tutorialDone) PlayerPrefs.SetInt(GameSettings.TutorialDoneKey, 1);
        }

        public static void ClearPrefs()
        {
            foreach (var k in new[] { GameSettings.MusicKey, GameSettings.SfxKey, GameSettings.ReduceMotionKey, GameSettings.TutorialDoneKey, GameSettings.VibrationKey, GameSettings.MusicLastKey, GameSettings.SfxLastKey, GameSettings.AgeKey })
                PlayerPrefs.DeleteKey(k);
            PlayerPrefs.DeleteKey(GameSettings.LevelKey);
            PlayerPrefs.DeleteKey(Bootstrap.RunKey);
            PlayerPrefs.DeleteKey(GameSettings.SeenKey);
            PlayerPrefs.DeleteKey(GameSettings.NoticedKey); // M50: "NEW" shown once
            PlayerPrefs.DeleteKey(Bootstrap.RunKey + ".bad");
            PlayerPrefs.DeleteKey(GameSettings.UnlockedKey);
            for (int l = 1; l <= Levels.Count; l++) PlayerPrefs.DeleteKey(GameSettings.StarsKeyPrefix + l);
            Juice.ReduceMotion = false;
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ClearPrefs();
            yield return Load();
        }

        [TearDown]
        public void TearDown() => ClearPrefs();

        [UnityTest]
        public IEnumerator Settings_SurviveSceneReload()
        {
            Assert.That(_boot.Settings.MusicVolume, Is.EqualTo(GameSettings.DefaultMusic).Within(1e-5f));
            _boot.Settings.MusicVolume = 0.5f;
            _boot.Settings.SfxVolume = 0.2f;
            _boot.Settings.ReduceMotion = true;
            _boot.SaveSettings();
            Juice.ReduceMotion = false;
            yield return Load();
            Assert.That(_boot.Settings.MusicVolume, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(AudioPlayer.MusicVolume, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(AudioPlayer.SfxVolume, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(Juice.ReduceMotion, Is.True);
        }
    
        RunScreen Run => Object.FindFirstObjectByType<RunScreen>();

        [UnityTest]
        public IEnumerator SettingsButtons_ChangeAndSave()
        {
            var run = Run;
            run.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            var panel = run.Settings;
            Assert.That(panel.gameObject.activeSelf, Is.True);
            panel.MusicToggle.onClick.Invoke(); // M9: switches (Flow design) instead of 10% steps
            Assert.That(_boot.Settings.MusicVolume, Is.EqualTo(0f));
            Assert.That(PlayerPrefs.GetFloat(GameSettings.MusicKey, -1f), Is.EqualTo(0f), "saved at once");
            panel.SoundToggle.onClick.Invoke();
            Assert.That(AudioPlayer.SfxVolume, Is.EqualTo(0f));
            panel.ReduceMotionToggle.onClick.Invoke();
            Assert.That(Juice.ReduceMotion, Is.True);
            panel.CloseButton.onClick.Invoke();
            Assert.That(panel.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator SettingsInBattle_PausesAndResumes()
        {
            var run = Run;
            run.BattleButton.onClick.Invoke();
            yield return null;
            run.Hud.PauseButton.onClick.Invoke(); // in battle the pause square is the way to Settings
            Assert.That(run.Paused, Is.True, "battle waits while settings are open");
            Assert.That(run.Settings.gameObject.activeSelf, Is.True);
            run.Settings.ResumeButton.onClick.Invoke();
            Assert.That(run.Paused, Is.False);
        }
    }
}
