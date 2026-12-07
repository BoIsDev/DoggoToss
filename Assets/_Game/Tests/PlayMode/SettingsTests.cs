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

        public static void ClearPrefs()
        {
            foreach (var k in new[] { GameSettings.MusicKey, GameSettings.SfxKey, GameSettings.ReduceMotionKey, GameSettings.TutorialDoneKey })
                PlayerPrefs.DeleteKey(k);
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
    }
}
