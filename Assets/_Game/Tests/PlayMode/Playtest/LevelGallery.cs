using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M14 screenshots for design review: level banners, the HUD chip, the level map, NEXT LEVEL. Explicit.</summary>
    [Explicit]
    public class LevelGallery
    {
        [UnityTest]
        public IEnumerator CaptureLevels()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m14");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("level1-start-banner");

            boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(1.6f);
            bot.Screenshot("level1-victory-next-level");
            run.Result.PlayAgain.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("level2-kit-popup"); // M44
            KitPopupTests.PickKit(run);
            yield return new WaitForSecondsRealtime(0.5f);
            bot.Screenshot("level2-start-banner");
            yield return new WaitForSecondsRealtime(3f);
            bot.Screenshot("level2-prepare");

            boot.Settings.RecordStars(1, 3);
            boot.Settings.RecordStars(2, 2);
            boot.Settings.Unlock(3);
            run.Hud.LevelButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("level-map-3-open");
            boot.Settings.Unlock(Levels.Count);
            run.LevelMap.Show();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("level-map-all-open");
            run.LevelMap.Card(5).onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.2f);
            bot.Screenshot("level-map-L5-selected");
            run.LevelMap.PlayButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            KitPopupTests.PickKit(run);
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("level5-start-banner");
            yield return new WaitForSecondsRealtime(3f);
            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(4f);
            bot.Screenshot("level5-battle");
            boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(1.6f);
            bot.Screenshot("level5-victory");
            bot.SaveLog();
        }
    }
}
