using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>Screenshots of every popup (Victory, View bag, Defeat, Settings, Pause) for design review. Explicit.</summary>
    [Explicit]
    public class PopupGallery
    {
        [UnityTest]
        public IEnumerator CapturePopups()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/popups");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("wave-preview-big");
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShowSeconds + WavePreviewPanel.ShrinkSeconds);
            bot.Screenshot("wave-preview-badge");

            run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3, Coins = 46, Kills = 60, Leaks = 0 });
            yield return new WaitForSecondsRealtime(1.2f);
            bot.Screenshot("victory-3-stars");
            run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 1, Coins = 9, Kills = 58, Leaks = 6 });
            yield return new WaitForSecondsRealtime(0.6f);
            bot.Screenshot("victory-1-star");
            run.Result.ViewBag.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("view-bag");
            run.Result.Show(new ResultInfo { Won = false, Title = "Defeat — reached wave 4", Wave = 4, WaveCount = 5, Coins = 12, Cause = "Boar got through" });
            yield return new WaitForSecondsRealtime(0.6f);
            bot.Screenshot("defeat");
            run.Result.Hide();

            run.Hud.SettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("settings");
            run.Settings.CloseButton.onClick.Invoke();

            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(2.5f);
            run.Paused = true;
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("pause");
            bot.SaveLog();
        }
    }
}
