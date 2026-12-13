using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// M27: every main screen on a spread of real device shapes (with their notch / home-indicator bands) for a layout
    /// review. Explicit — run: PLATFORM=PlayMode tools/run-tests.sh DoggoToss.Tests.PlayMode.DeviceGallery
    /// </summary>
    [Explicit]
    public class DeviceGallery
    {
        // name|width|height|insets in px (left, bottom, right, top)
        static readonly string[] Devices =
        {
            "mac-window-540x960|540|960|0|0|0|0",
            "iphone-se-750x1334|750|1334|0|0|0|0",
            "iphone-15-1179x2556|1179|2556|0|102|0|177",
            "android-1080x2340|1080|2340|0|0|0|90",
            "small-720x1280|720|1280|0|0|0|0",
            "fold-cover-904x2316|904|2316|0|0|0|80",
            "fold-open-1812x2176|1812|2176|0|0|0|60",
            "tablet-1600x2560|1600|2560|0|0|0|0",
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
            var bot = new UiBot(w, h, "docs/superpowers/evidence/m27/" + name);
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            boot.Settings.Unlock(5); // the user's case: level 4 being played, 1–3 won
            boot.Settings.RecordStars(1, 2);
            boot.Settings.RecordStars(2, 2);
            boot.Settings.RecordStars(3, 2);
            boot.Settings.RecordStars(4, 1);
            boot.PlayLevel(4);
            yield return null;
            KitPopupTests.PickKit();
            foreach (var c in "MCA") boot.Settings.MarkSeen(c);
            run.ShowHome();
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("home");
            run.Home.LevelsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("map");
            run.LevelMap.Hide();
            run.Home.CollectionButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("collection");
            run.Collection.Hide();
            run.Home.PlayButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            bot.Screenshot("prepare-wave-popup");
            run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(3f);
            bot.Screenshot("prepare");
            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(3f);
            bot.Screenshot("battle");
            run.Paused = true;
            yield return new WaitForSecondsRealtime(0.3f);
            bot.Screenshot("pause");
            run.Paused = false;
            boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(1.6f);
            bot.Screenshot("victory");
            bot.SaveLog();
        }
    }
}
