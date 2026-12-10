using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M22 screenshots: Home (fresh / continuing), settings over Home, pause and result with HOME. Explicit.</summary>
    [Explicit]
    public class HomeGallery
    {
        [TearDown]
        public void TearDown() => Bootstrap.ShowHomeOnLaunch = false;

        [UnityTest]
        public IEnumerator CaptureHome([Values("1080x1920", "1536x2048", "1080x2400")] string size)
        {
            var wh = size.Split('x');
            SettingsTests.ResetPrefs(tutorialDone: true);
            Bootstrap.ShowHomeOnLaunch = true;
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(int.Parse(wh[0]), int.Parse(wh[1]), "docs/superpowers/evidence/m22/" + size);
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("home");
            run.Home.SettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("home-settings");
            run.Settings.CloseButton.onClick.Invoke();
            run.Home.PlayButton.onClick.Invoke();
            run.WavePanel.CloseTap();
            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1f);
            run.Paused = true;
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("pause-with-home");
            run.Settings.HomeButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("home-continue");
            run.Home.PlayButton.onClick.Invoke();
            boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(1.6f);
            bot.Screenshot("victory-with-home");
            Bootstrap.ShowHomeOnLaunch = false;
            bot.SaveLog();
        }
    }
}
