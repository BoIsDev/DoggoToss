using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M9: Victory / Defeat / Settings popups rebuilt from the team's Google Flow design.</summary>
    public class PopupDesignTests
    {
        RunScreen _run;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown()
        {
            KitArt.HidePopupArt = false;
            SettingsTests.ClearPrefs();
        }

        static Rect World(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }

        void AssertOnScreen(RectTransform rt, string what)
        {
            var screen = World(_run.GetComponent<PrepareScreen>().Stage);
            var r = World(rt);
            Assert.That(r.xMin, Is.GreaterThanOrEqualTo(screen.xMin - 0.01f), what);
            Assert.That(r.xMax, Is.LessThanOrEqualTo(screen.xMax + 0.01f), what);
            Assert.That(r.yMin, Is.GreaterThanOrEqualTo(screen.yMin - 0.01f), what);
            Assert.That(r.yMax, Is.LessThanOrEqualTo(screen.yMax + 0.01f), what);
        }

        [UnityTest]
        public IEnumerator Victory_FlowArt_StarsWaveRewards()
        {
            _run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 2, Coins = 117, Kills = 47, Leaks = 3 });
            yield return null;
            var r = _run.Result;
            Assert.That(r.HeaderSprite, Is.SameAs(KitArt.Popup("header-victory")));
            Assert.That(r.StarsLit, Is.EqualTo(2));
            Assert.That(r.WaveText, Is.EqualTo("WAVE 5/5 CLEAR!"));
            Assert.That(r.RewardTexts, Is.EqualTo(new[] { "+117", "47", "+1" }));
            Assert.That(r.PlayAgainLabel, Is.EqualTo("PLAY AGAIN"));
            Assert.That(r.PlayAgain.image.sprite, Is.SameAs(KitArt.Popup("button-green")));
            Assert.That(r.ViewBag.image.sprite, Is.SameAs(KitArt.Popup("button-orange")));
            AssertOnScreen(r.Panel, "victory popup on screen");
            AssertOnScreen((RectTransform)r.PlayAgain.transform, "play again on screen");
        }

        [UnityTest]
        public IEnumerator Defeat_FlowArt_WaveCauseCoins()
        {
            _run.Result.Show(new ResultInfo { Won = false, Title = "Defeat — reached wave 4", Wave = 4, WaveCount = 5, Coins = 20, Cause = "Raccoon got through" });
            yield return null;
            var r = _run.Result;
            Assert.That(r.HeaderSprite, Is.SameAs(KitArt.Popup("header-defeat-blank")), "M32: the bone label is written by the game");
            Assert.That(r.StarsLit, Is.EqualTo(0));
            Assert.That(r.WaveText, Is.EqualTo("REACHED WAVE 4/5"));
            Assert.That(r.CauseText, Is.EqualTo("Raccoon got through"));
            Assert.That(r.RewardTexts, Is.EqualTo(new[] { "+20" }));
            Assert.That(r.PlayAgainLabel, Is.EqualTo("TRY AGAIN"));
            Assert.That(r.Celebrating, Is.False);
            AssertOnScreen(r.Panel, "defeat popup on screen");
        }

        [Test]
        public void Stars_FollowTheHpLeft()
        {
            Assert.That(RunScreen.StarsFor(100, 100), Is.EqualTo(3));
            Assert.That(RunScreen.StarsFor(70, 100), Is.EqualTo(3));
            Assert.That(RunScreen.StarsFor(50, 100), Is.EqualTo(2));
            Assert.That(RunScreen.StarsFor(10, 100), Is.EqualTo(1));
            Assert.That(RunScreen.StarsFor(0, 100), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Settings_FlowArt_TogglesSaveAtOnce()
        {
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            var s = _run.Settings;
            Assert.That(s.HeaderSprite, Is.SameAs(KitArt.Popup("header-settings")));
            Assert.That(s.LanguageText, Is.EqualTo("ENGLISH"));
            AssertOnScreen(s.Panel, "settings on screen");

            Assert.That(s.IsOn(s.MusicToggle), Is.True);
            s.MusicToggle.onClick.Invoke();
            Assert.That(_boot.Settings.MusicVolume, Is.EqualTo(0f));
            Assert.That(PlayerPrefs.GetFloat(GameSettings.MusicKey, -1f), Is.EqualTo(0f), "saved at once");
            Assert.That(s.IsOn(s.MusicToggle), Is.False);
            Assert.That(s.MusicToggle.image.sprite, Is.SameAs(KitArt.Popup("toggle-off")));
            s.MusicToggle.onClick.Invoke();
            Assert.That(_boot.Settings.MusicVolume, Is.EqualTo(GameSettings.DefaultMusic).Within(1e-5f));

            s.SoundToggle.onClick.Invoke();
            Assert.That(AudioPlayer.SfxVolume, Is.EqualTo(0f));
            s.VibrationToggle.onClick.Invoke();
            Assert.That(_boot.Settings.Vibration, Is.False);
            Assert.That(PlayerPrefs.GetInt(GameSettings.VibrationKey, -1), Is.EqualTo(0));
            s.ReduceMotionToggle.onClick.Invoke();
            Assert.That(Juice.ReduceMotion, Is.True);

            s.CloseX.onClick.Invoke();
            Assert.That(s.gameObject.activeSelf, Is.False, "the red ✕ closes too");
        }

        [UnityTest]
        public IEnumerator MissingArt_FallsBackToTextTitles()
        {
            KitArt.HidePopupArt = true; // a stripped / renamed Resources folder
            _run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3 });
            yield return null;
            Assert.That(_run.Result.HeaderShown, Is.False, "no white slab where the art was");
            Assert.That(_run.Result.FallbackTitle, Is.EqualTo("VICTORY!"));
            _run.Result.Hide();
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Settings.HeaderShown, Is.False);
            Assert.That(_run.Settings.FallbackTitle, Is.EqualTo("SETTINGS"));
        }

        [UnityTest]
        public IEnumerator ShowingTwiceQuickly_KeepsPlayAgainBesideViewBag()
        {
            _run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3 });
            yield return null;
            _run.Result.Show(new ResultInfo { Won = false, Title = "Defeat", Wave = 3, WaveCount = 5, Cause = "Slime got through" });
            yield return new WaitForSecondsRealtime(0.5f);
            var play = World((RectTransform)_run.Result.PlayAgain.transform);
            var bag = World((RectTransform)_run.Result.ViewBag.transform);
            Assert.That(play.center.y, Is.EqualTo(bag.center.y).Within(bag.height * 0.02f), "both buttons on one row");
        }
    }
}
