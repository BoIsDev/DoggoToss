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
    /// <summary>M22 (step 4): the app opens on Home (Flow mockup "option A"); PLAY / CONTINUE, LEVELS, SETTINGS, HOME buttons in game.</summary>
    public class HomeTests
    {
        RunScreen _run;
        Bootstrap _boot;
        HomeScreen Home => _run.Home;

        IEnumerator Launch()
        {
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Bootstrap.ShowHomeOnLaunch = true;
            yield return Launch();
        }

        [TearDown]
        public void TearDown()
        {
            Bootstrap.ShowHomeOnLaunch = false;
            SettingsTests.ClearPrefs();
        }

        [UnityTest]
        public IEnumerator App_OpensOnHome_PlayStartsTheRun()
        {
            Assert.That(Home.IsShown, Is.True);
            Assert.That(Home.PlayLabel, Is.EqualTo("PLAY"));
            Assert.That(Home.LevelLabel, Is.EqualTo("LEVEL 1 · BACKYARD"));
            Assert.That(Home.StarsLabel, Is.EqualTo("0/15"));
            Assert.That(Home.transform.GetSiblingIndex(), Is.EqualTo(Home.transform.parent.childCount - 1), "above the run");
            Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.False);
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
        }

        [UnityTest]
        public IEnumerator SavedRun_ShowsContinue_WithItsWave()
        {
            var flow = new RunFlow(Levels.Build(GdV1.Build(), 1), 99);
            flow.StartBattle();
            for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Prepare));
            PlayerPrefs.SetString(Bootstrap.RunKey, RunSnapshot.Capture(flow, 1));
            yield return Launch();
            Assert.That(Home.PlayLabel, Is.EqualTo("CONTINUE"));
            Assert.That(Home.LevelLabel, Is.EqualTo("LEVEL 1 · BACKYARD · WAVE 2"));
            foreach (var t in Home.GetComponentsInChildren<Text>())
                if (!string.IsNullOrEmpty(t.text))
                    Assert.That(t.preferredWidth, Is.LessThanOrEqualTo(t.rectTransform.rect.width + 1f), $"'{t.text}' fits (M25: CONTINUE ran over the ▶)");
        }

        [UnityTest]
        public IEnumerator Levels_OpensTheMap_AChoiceStartsThatLevel()
        {
            _boot.Settings.Unlock(2);
            Home.LevelsButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.True);
            Assert.That(_run.LevelMap.transform.GetSiblingIndex(), Is.GreaterThan(Home.transform.GetSiblingIndex()), "over Home");
            _run.LevelMap.Card(2).onClick.Invoke();
            _run.LevelMap.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(Home.IsShown, Is.False, "straight into the chosen level");
        }

        [UnityTest]
        public IEnumerator Settings_OpensOverHome()
        {
            Home.SettingsButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Settings.gameObject.activeSelf, Is.True);
            Assert.That(_run.Settings.transform.GetSiblingIndex(), Is.GreaterThan(Home.transform.GetSiblingIndex()));
            _run.Settings.CloseButton.onClick.Invoke();
            Assert.That(Home.IsShown, Is.True);
        }

        [UnityTest]
        public IEnumerator HomeFromPause_KeepsTheBattlePaused_ContinueReturns()
        {
            Home.PlayButton.onClick.Invoke();
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            _run.Settings.HomeButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.True);
            Assert.That(_run.Paused, Is.True, "nothing moves behind Home");
            Assert.That(Home.PlayLabel, Is.EqualTo("CONTINUE"));
            Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.False);
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Battle), "the same battle, still paused");
            Assert.That(_run.Paused, Is.True);
        }

        [UnityTest]
        public IEnumerator HomeFromTheResult_PlayStartsTheNextLevel()
        {
            Home.PlayButton.onClick.Invoke();
            _boot.Flow.DebugFinish(won: true);
            yield return new WaitForSecondsRealtime(0.9f);
            _run.Result.HomeButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.True);
            Assert.That(Home.PlayLabel, Is.EqualTo("PLAY"));
            Assert.That(Home.LevelLabel, Is.EqualTo("LEVEL 2 · NIGHT FLYERS"), "the win opened level 2");
            Assert.That(Home.StarsLabel, Does.Not.StartWith("0/"));
            Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(_run.Result.gameObject.activeSelf, Is.False, "the result popup is gone");
        }

        [UnityTest]
        public IEnumerator HomeTexts_Fit()
        {
            yield return null;
            foreach (var t in Home.GetComponentsInChildren<Text>())
            {
                if (string.IsNullOrEmpty(t.text) || t.horizontalOverflow == HorizontalWrapMode.Wrap) continue;
                Assert.That(t.preferredWidth, Is.LessThanOrEqualTo(t.rectTransform.rect.width + 1f), $"'{t.text}' fits");
            }
        }

        Transform TopActive()
        {
            var p = Home.transform.parent;
            for (int i = p.childCount - 1; i >= 0; i--) if (p.GetChild(i).gameObject.activeSelf) return p.GetChild(i);
            return null;
        }

        IEnumerator PausedBattleBehindHome()
        {
            Home.PlayButton.onClick.Invoke();
            _run.WavePanel.CloseTap();
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            _run.Settings.HomeButton.onClick.Invoke();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Fix_FocusLossOnHome_DoesNotPopThePauseOverIt()
        {
            yield return PausedBattleBehindHome();
            _run.SendMessage("OnApplicationFocus", false); // the notification shade / alt-tab
            yield return null;
            Assert.That(_run.Settings.gameObject.activeSelf, Is.False, "no RESUME popup above Home (it would resume the fight behind it)");
            Assert.That(TopActive(), Is.SameAs(Home.transform));
            Home.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Settings.gameObject.activeSelf && _run.Settings.BattleMode, Is.True, "CONTINUE brings the pause popup back");
        }

        [UnityTest]
        public IEnumerator Fix_PlayingCardFromHome_ReturnsToThePausedBattleWithItsPopup()
        {
            yield return PausedBattleBehindHome();
            Home.LevelsButton.onClick.Invoke();
            yield return null;
            _run.LevelMap.Card(1).onClick.Invoke();
            _run.LevelMap.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(Home.IsShown, Is.False);
            Assert.That(_run.Settings.gameObject.activeSelf && _run.Settings.BattleMode, Is.True, "not a frozen battle with no way out");
        }

        [UnityTest]
        public IEnumerator Fix_SettingsFromHome_OffersNoTutorialLevelsOrHome()
        {
            Home.SettingsButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Settings.ReplayTutorial.gameObject.activeSelf, Is.False, "the tutorial points at the bag hidden behind Home");
            Assert.That(_run.Settings.LevelsButton.gameObject.activeSelf, Is.False, "Home has its own LEVELS");
            Assert.That(_run.Settings.HomeButton.gameObject.activeSelf, Is.False, "already Home");
            _run.Settings.CloseButton.onClick.Invoke();
            Assert.That(TopActive(), Is.SameAs(Home.transform), "Home on top again");
            _run.Hud.SettingsButton.onClick.Invoke(); // later, in the run: the full popup again
            Home.PlayButton.onClick.Invoke();
            _run.Hud.SettingsButton.onClick.Invoke();
            Assert.That(_run.Settings.HomeButton.gameObject.activeSelf, Is.True);
        }


        static Rect W(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }

        [UnityTest]
        public IEnumerator Playtest_NoTagline_LevelTagWithName_ClearOfPlay_ShibaWhole()
        {
            yield return null;
            // M43 (user): no tagline under the logo, and the logo has no ribbon left.
            Assert.That(Home.transform.Find("Logo/Tagline"), Is.Null, "user: TOY-TOSSING ADVENTURE! is gone");
            var logoImg = Home.transform.Find("Logo").GetComponent<Image>();
            var lr = ((RectTransform)logoImg.transform).rect;
            Assert.That(lr.width / lr.height, Is.EqualTo(logoImg.sprite.rect.width / logoImg.sprite.rect.height).Within(0.02f), "drawn at its own shape");
            // M43 (user): the level and its name on a flat cream tag, the words straight, on one line, inside it.
            var tagImg = Home.RibbonRect.GetComponent<Image>();
            Assert.That(tagImg.sprite, Is.SameAs(KitArt.Popup("cream-pill")));
            var label = Home.RibbonRect.GetComponentInChildren<Text>();
            Canvas.ForceUpdateCanvases();
            Assert.That(label.cachedTextGenerator.lineCount, Is.EqualTo(1), "one line");
            Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 0.5f), "the words fit");
            Assert.That(label.rectTransform.rect.width, Is.LessThanOrEqualTo(Home.RibbonRect.rect.width - 48f), "clear of the tag's ends");
            var frame = Home.transform.Find("Frame");
            Assert.That(frame == null || !frame.gameObject.activeSelf, Is.True, "user: no outer wooden frame");
            var play = W((RectTransform)Home.PlayButton.transform);
            var ribbon = W(Home.RibbonRect);
            float gap = play.yMin - ribbon.yMax, unit = play.height / ((RectTransform)Home.PlayButton.transform).rect.height;
            Assert.That(gap / unit, Is.GreaterThanOrEqualTo(14f), "user: LEVEL ribbon further below PLAY");
            var shiba = KitArt.Popup("home-shiba");
            Assert.That(shiba.rect.width, Is.GreaterThanOrEqualTo(335f), "user: the Shiba was cut on its right (ball hand)");
        }

    }
}
