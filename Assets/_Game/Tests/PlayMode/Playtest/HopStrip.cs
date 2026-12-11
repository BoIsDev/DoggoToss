using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode.Playtest
{
    /// <summary>M38: frames of the Shiba hopping between level coins. Explicit.</summary>
    [Explicit("evidence capture")]
    public class HopStrip
    {
        [UnityTest]
        public IEnumerator CaptureHop()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m38-hop");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            boot.Settings.Unlock(4);
            run.LevelMap.Show();
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("on-1");
            run.LevelMap.Card(3).onClick.Invoke();
            float t = 0f;
            foreach (float at in new[] { 0.1f, 0.21f, 0.32f, 0.46f, 0.8f })
            {
                yield return new WaitForSecondsRealtime(at - t);
                t = at;
                bot.Screenshot($"hop-{Mathf.RoundToInt(at * 1000)}ms");
            }
            run.LevelMap.Card(2).onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);
            bot.Screenshot("on-2");
            bot.SaveLog();
        }
    }
}
