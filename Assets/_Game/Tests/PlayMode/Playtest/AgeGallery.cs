using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode.Playtest
{
    /// <summary>M64: the birth-year question on a phone and on a short screen. Explicit.</summary>
    [Explicit("evidence capture")]
    public class AgeGallery
    {
        [TearDown]
        public void TearDown() { Bootstrap.ShowHomeOnLaunch = false; SettingsTests.ClearPrefs(); }

        [UnityTest]
        public IEnumerator Capture([Values(1920, 2400, 1440)] int height)
        {
            SettingsTests.ClearPrefs();
            Bootstrap.ShowHomeOnLaunch = true;
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, height, "docs/superpowers/evidence/m64/" + height);
            yield return new WaitForSecondsRealtime(1f);
            var age = Object.FindFirstObjectByType<RunScreen>().AgePopup;
            bot.Screenshot($"age-empty-{height}");
            foreach (int d in new[] { 2, 0, 1 }) age.Key(d).onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot($"age-typing-{height}");
            age.DeleteButton.onClick.Invoke();
            foreach (int d in new[] { 9, 9 }) age.Key(d).onClick.Invoke();
            age.OkButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot($"age-wrong-year-{height}");
        }
    }
}
