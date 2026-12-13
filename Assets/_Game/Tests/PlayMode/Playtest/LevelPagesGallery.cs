using System.Collections;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// M47: the paged level map (levels 6–10 with 7 being played, then 16–20) on three phone shapes, for the layout
    /// review. Explicit — run: PLATFORM=PlayMode tools/run-tests.sh DoggoToss.Tests.PlayMode.LevelPagesGallery
    /// </summary>
    [Explicit]
    public class LevelPagesGallery
    {
        static readonly string[] Devices =
        {
            "mac-window-540x960|540|960|0|0|0|0",
            "iphone-15-1179x2556|1179|2556|0|102|0|177",
            "ipad-1536x2048|1536|2048|0|40|0|48",
        };

        [TearDown]
        public void TearDown()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            SafeAreaFitter.SimulatedInsets = null;
        }

        [UnityTest]
        public IEnumerator Capture([ValueSource(nameof(Devices))] string device)
        {
            var f = device.Split('|');
            string name = f[0];
            int w = int.Parse(f[1]), h = int.Parse(f[2]);
            float l = float.Parse(f[3]) / w, b = float.Parse(f[4]) / h, r = float.Parse(f[5]) / w, t = float.Parse(f[6]) / h;
            SettingsTests.ResetPrefs(tutorialDone: true);
            SafeAreaFitter.SimulatedInsets = new Vector4(l, b, r, t);
            Bootstrap.ShowHomeOnLaunch = true;
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(w, h, "docs/superpowers/evidence/m47/" + name);
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            boot.Settings.Unlock(8);
            for (int lv = 1; lv <= 6; lv++) boot.Settings.RecordStars(lv, 1 + lv % 3);
            boot.PlayLevel(7);
            yield return null;
            KitPopupTests.PickKit();
            run.ShowHome();
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("home");
            run.Home.LevelsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("map-page2");
            run.LevelMap.NextPage.onClick.Invoke();
            run.LevelMap.NextPage.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("map-page4");
            bot.SaveLog();
        }
    }
}
