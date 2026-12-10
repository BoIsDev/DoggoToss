using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M17: the main screens on an iPad (4:3) and a tall phone (20:9) for a layout review. Explicit.</summary>
    [Explicit]
    public class LayoutGallery
    {
        [UnityTest]
        public IEnumerator CaptureOtherScreens([Values("1536x2048", "1080x2400")] string size)
        {
            var wh = size.Split('x');
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(int.Parse(wh[0]), int.Parse(wh[1]), "docs/superpowers/evidence/m17/" + size);
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("prepare-banner");
            yield return new WaitForSecondsRealtime(3f);
            bot.Screenshot("prepare");
            run.Hud.SettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("settings");
            boot.Settings.Unlock(3);
            boot.Settings.RecordStars(1, 2);
            run.Settings.LevelsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("level-map");
            run.LevelMap.Hide();
            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(4f);
            bot.Screenshot("battle");
            boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(1.6f);
            bot.Screenshot("victory");
            bot.SaveLog();
        }
    }
}
