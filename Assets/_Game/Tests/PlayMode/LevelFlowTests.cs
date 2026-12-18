using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// M14: a win unlocks the next level and NEXT LEVEL plays it; defeat retries; the HUD names the level and opens the
    /// level map while preparing; the map starts any opened level and keeps locked ones shut; each run opens with a banner.
    /// </summary>
    public class LevelFlowTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        /// <summary>M18: the wave popup waits for a tap; the level banner follows once it folds.</summary>
        IEnumerator FoldPreview(RunScreen run = null)
        {
            (run ?? _run).WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
        }

        IEnumerator Finish(bool won)
        {
            _boot.Flow.DebugFinish(won);
            yield return new WaitForSecondsRealtime(0.9f);
        }

        [UnityTest]
        public IEnumerator FreshPlayer_StartsAtLevel1_TheGdRun_WithItsBanner()
        {
            Assert.That(_boot.Level, Is.EqualTo(1));
            Assert.That(_screen.Hud.LevelLabel, Is.EqualTo("LEVEL 1"));
            Assert.That(_boot.Flow.Balance.Waves.Select(w => w.SpawnCodes), Is.EqualTo(Levels.WaveCodes(1))); // M53: level 1's own waves
            Assert.That(_run.WavePanel.Expanded, Is.True);
            Assert.That(_run.LevelBanner.Showing, Is.False, "review M18: not hidden under the wave popup — it waits");
            yield return FoldPreview();
            Assert.That(_run.LevelBanner.Showing, Is.True, "each run opens with its level banner");
            StringAssert.Contains("LEVEL 1", _run.LevelBanner.Caption);
            StringAssert.Contains(Levels.Name(1).ToUpperInvariant(), _run.LevelBanner.Caption);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Victory_UnlocksNext_RecordsStars_AndNextLevelPlaysIt()
        {
            yield return Finish(won: true);
            Assert.That(_boot.Settings.UnlockedLevel, Is.EqualTo(2));
            Assert.That(_boot.Settings.BestStars(1), Is.GreaterThan(0), "the win's stars are remembered");
            Assert.That(_run.Result.PlayAgainLabel, Is.EqualTo("NEXT LEVEL"));
            Assert.That(_run.Result.FooterText, Is.EqualTo("LEVEL 2 UNLOCKED!"));
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            KitPopupTests.PickKit(); // M44: the kit first, then the wave preview
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(_screen.Hud.LevelLabel, Is.EqualTo("LEVEL 2"));
            Assert.That(_boot.Flow.Balance.Waves.Select(w => w.SpawnCodes), Is.EqualTo(Levels.Build(GdV1.Build(), 2).Waves.Select(w => w.SpawnCodes)));
            yield return FoldPreview();
            StringAssert.Contains(Levels.Name(2).ToUpperInvariant(), _run.LevelBanner.Caption);
            Assert.That(PlayerPrefs.GetInt(GameSettings.UnlockedKey, 1), Is.EqualTo(2), "saved at once");
        }

        [UnityTest]
        public IEnumerator Defeat_TryAgain_KeepsTheLevel_AndUnlocksNothing()
        {
            yield return Finish(won: false);
            Assert.That(_run.Result.PlayAgainLabel, Is.EqualTo("TRY AGAIN"));
            Assert.That(_boot.Settings.UnlockedLevel, Is.EqualTo(1));
            Assert.That(_boot.Settings.BestStars(1), Is.EqualTo(0), "a loss records no stars");
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ReplayingAnOpenedLevel_WinsWithoutAnUnlockLine()
        {
            _boot.Settings.Unlock(2);
            yield return Finish(won: true);
            Assert.That(_run.Result.FooterText, Does.Not.Contain("UNLOCKED"), "level 2 was open already");
            Assert.That(_run.Result.PlayAgainLabel, Is.EqualTo("NEXT LEVEL"));
        }

        [UnityTest]
        public IEnumerator LastLevel_Victory_PlaysAgain_NoUnlockLine()
        {
            _boot.Settings.Unlock(Levels.Count);
            _boot.PlayLevel(Levels.Count);
            yield return null;
            KitPopupTests.PickKit();
            yield return Finish(won: true);
            Assert.That(_run.Result.PlayAgainLabel, Is.EqualTo("PLAY AGAIN"));
            Assert.That(_run.Result.FooterText, Does.Not.Contain("UNLOCKED"));
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(Levels.Count));
        }

        [UnityTest]
        public IEnumerator Settings_HasALevelsButton_WhilePreparing()
        {
            yield return null;
            _run.Hud.SettingsButton.onClick.Invoke();
            Assert.That(_run.Settings.LevelsButton.gameObject.activeSelf, Is.True);
            _run.Settings.LevelsButton.onClick.Invoke();
            Assert.That(_run.Settings.gameObject.activeSelf, Is.False);
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.True);
            _run.LevelMap.CloseX.onClick.Invoke();
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            Assert.That(_run.Settings.LevelsButton.gameObject.activeSelf, Is.False, "not on the pause screen");
        }

        [UnityTest]
        public IEnumerator LevelChip_OpensTheMap_WhilePreparing_Only()
        {
            yield return null;
            _screen.Hud.LevelButton.onClick.Invoke();
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.True);
            _run.LevelMap.CloseX.onClick.Invoke();
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.False);
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_screen.Hud.LevelButton.interactable, Is.False, "no level switching mid-battle");
        }

        [UnityTest]
        public IEnumerator LevelMap_LockedNodesStayShut_OpenedOnesSelect_PlayStartsThem()
        {
            _boot.Settings.Unlock(2);
            _boot.Settings.RecordStars(1, 3);
            _run.LevelMap.Show();
            yield return null;
            Assert.That(_run.LevelMap.CardCount, Is.EqualTo(LevelMapPanel.PerPage), "M47: one page of coins");
            Assert.That(_run.LevelMap.IsLocked(1), Is.False);
            Assert.That(_run.LevelMap.IsLocked(2), Is.False);
            Assert.That(_run.LevelMap.IsLocked(3), Is.True);
            Assert.That(_run.LevelMap.StarsLit(1), Is.EqualTo(3));
            Assert.That(_run.LevelMap.IsCurrent(1), Is.True, "the level being played is marked");
            Assert.That(_run.LevelMap.Selected, Is.EqualTo(1), "opens on the level being played");
            _run.LevelMap.Card(3).onClick.Invoke();
            yield return null;
            Assert.That(_run.LevelMap.Selected, Is.EqualTo(1), "a locked node does nothing");
            Assert.That(_boot.Level, Is.EqualTo(1));
            _run.LevelMap.Card(2).onClick.Invoke();
            yield return null;
            Assert.That(_run.LevelMap.Selected, Is.EqualTo(2), "M23 (trail map): a tap selects…");
            Assert.That(_run.LevelMap.DetailName, Is.EqualTo("LEVEL 2: " + Levels.Name(2).ToUpperInvariant()), "…and the panel's tag tells what it is");
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.True);
            _run.LevelMap.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2), "PLAY starts it");
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.False);
            Assert.That(_boot.Flow.Wave, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LevelMap_TextsFitTheirCards_AtPhoneWidth()
        {
            _boot.Settings.Unlock(Levels.Count);
            _run.LevelMap.Show();
            yield return null;
            for (int level = 1; level <= Levels.Count; level++)
            {
                _run.LevelMap.Card(level).onClick.Invoke(); // the detail panel shows this level's name and twist
                foreach (var t in _run.LevelMap.Texts(level))
                {
                    var r = t.rectTransform.rect;
                    if (t.horizontalOverflow != HorizontalWrapMode.Wrap) // wrapped lines only need the height
                        Assert.That(t.preferredWidth, Is.LessThanOrEqualTo(r.width + 1f), $"L{level} '{t.text}' too wide");
                    Assert.That(t.preferredHeight, Is.LessThanOrEqualTo(r.height + 1f), $"L{level} '{t.text}' too tall");
                }
            }
            var corners = new Vector3[4];
            var stage = new Vector3[4];
            _run.LevelMap.Panel.GetWorldCorners(corners);
            ((RectTransform)_screen.Stage).GetWorldCorners(stage);
            const float eps = 0.01f;
            Assert.That(corners[0].x >= stage[0].x - eps && corners[0].y >= stage[0].y - eps
                        && corners[2].x <= stage[2].x + eps && corners[2].y <= stage[2].y + eps, Is.True,
                $"the map fits the screen: {corners[0]}..{corners[2]} in {stage[0]}..{stage[2]}");
        }
            [UnityTest]
        public IEnumerator Fix_StarsSavedTheMomentTheRunIsWon_AndNextLevelBecomesCurrent()
        {
            _boot.Flow.DebugFinish(won: true);
            Assert.That(_boot.Settings.BestStars(1), Is.GreaterThan(0), "no gap where a restart keeps the unlock but loses the stars");
            Assert.That(PlayerPrefs.GetInt(GameSettings.StarsKeyPrefix + 1, 0), Is.GreaterThan(0));
            Assert.That(PlayerPrefs.GetInt(GameSettings.LevelKey, 1), Is.EqualTo(2), "quitting on the result still continues at level 2");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Fix_TappingThePlayingCard_JustClosesTheMap()
        {
            var flow = _boot.Flow;
            _run.LevelMap.Show();
            yield return null;
            _run.LevelMap.Card(1).onClick.Invoke();
            _run.LevelMap.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.False);
            Assert.That(_boot.Flow, Is.SameAs(flow), "the run in progress is kept");
        }

        [UnityTest]
        public IEnumerator Fix_LevelChip_StaysInsideTheHudBand_AndTheWavePillOpensTheMapToo()
        {
            yield return null;
            var chip = (RectTransform)_screen.Hud.LevelButton.transform;
            float bottom = -chip.anchoredPosition.y + chip.sizeDelta.y;
            Assert.That(bottom, Is.LessThanOrEqualTo(LayoutMath.HudHeight + 0.5f), "clear of the summary line and the detail card");
            _screen.Hud.WavePill.GetComponent<Button>().onClick.Invoke();
            Assert.That(_run.LevelMap.gameObject.activeSelf, Is.True, "a bigger target than the small chip");
        }

        [UnityTest]
        public IEnumerator Fix_Banner_WaitsForTheTutorial_AndNamesTheTwist()
        {
            SettingsTests.ResetPrefs(tutorialDone: false);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            Assert.That(run.Tutorial.IsShown, Is.True);
            Assert.That(run.LevelBanner.Showing, Is.False, "the first-run tutorial is not covered");
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _boot.Settings.Unlock(2);
            _boot.Settings.TutorialDone = true;
            _boot.PlayLevel(2);
            yield return null;
            KitPopupTests.PickKit();
            yield return FoldPreview(run);
            StringAssert.Contains(Levels.Twist(2), run.LevelBanner.Caption);
            Assert.That(run.LevelBanner.TextHeight, Is.LessThanOrEqualTo(run.LevelBanner.Box.rect.height - 8f), "three lines inside the ribbon");
        }

        [UnityTest]
        public IEnumerator LevelBanner_EveryLevel_FitsInsideItsRibbon()
        {
            // M49 (user): the level's text ran past the ribbon; it now shrinks to fit.
            var run = Object.FindFirstObjectByType<RunScreen>();
            yield return null;
            var banner = run.LevelBanner;
            for (int level = 1; level <= Levels.Count; level++)
            {
                banner.Show(RunScreen.LevelBannerText(level), 2f);
                var box = banner.Box.rect;
                Assert.That(banner.TextWidth, Is.LessThanOrEqualTo(box.width - 2f * BannerView.Pad + 1f), $"level {level} fits across");
                Assert.That(banner.TextHeight, Is.LessThanOrEqualTo(box.height - 8f), $"level {level} fits top to bottom");
                StringAssert.Contains(Levels.Twist(level), banner.Caption);
            }
            banner.Show(new string('W', 60), 1f);
            Assert.That(banner.TextWidth, Is.LessThanOrEqualTo(banner.Box.rect.width - 2f * BannerView.Pad + 1f), "even a long caption");
            banner.Hide();
        }

        [UnityTest]
        public IEnumerator TrailMap_NodesSitOnThePath_InOrderUpTheScreen_ClearOfThePanel()
        {
            _boot.Settings.Unlock(Levels.Count);
            _run.LevelMap.Show();
            yield return null;
            var panel = World((RectTransform)_run.LevelMap.PlayButton.transform.parent);
            float prevY = float.MinValue;
            for (int level = 1; level <= LevelMapPanel.PerPage; level++) // M47: every page uses the same five spots
            {
                var node = World((RectTransform)_run.LevelMap.Card(level).transform);
                Assert.That(node.center.y, Is.GreaterThan(prevY), $"L{level} above L{level - 1} (the path climbs)");
                prevY = node.center.y;
                Assert.That(node.Overlaps(panel), Is.False, $"L{level} clear of the detail panel");
                for (int other = 1; other < level; other++)
                    Assert.That(node.Overlaps(World((RectTransform)_run.LevelMap.Card(other).transform)), Is.False, $"L{level} does not cover L{other} (taps)");
            }
        }

        // M47: twenty levels, five to a page.
        [UnityTest]
        public IEnumerator LevelMap_Pages_OpenOnTheCurrentLevel_ArrowsTurnThem()
        {
            Assert.That(LevelMapPanel.PageCount, Is.EqualTo(4));
            _boot.Settings.Unlock(8);
            _boot.PlayLevel(7);
            yield return null;
            KitPopupTests.PickKit();
            _run.LevelMap.Show();
            yield return null;
            Assert.That(_run.LevelMap.Page, Is.EqualTo(1), "opens on level 7's page");
            Assert.That(_run.LevelMap.PageName, Is.EqualTo("LEVELS 6-10"));
            Assert.That(_run.LevelMap.IsCurrent(7), Is.True);
            Assert.That(_run.LevelMap.IsLocked(8), Is.False);
            Assert.That(_run.LevelMap.IsLocked(9), Is.True);
            Assert.That(_run.LevelMap.PrevPage.gameObject.activeSelf && _run.LevelMap.NextPage.gameObject.activeSelf, Is.True);
            Assert.That(_run.LevelMap.ShibaRect.gameObject.activeSelf, Is.True, "the Shiba sits on level 7");

            _run.LevelMap.NextPage.onClick.Invoke();
            Assert.That(_run.LevelMap.Page, Is.EqualTo(2));
            Assert.That(_run.LevelMap.PageName, Is.EqualTo("LEVELS 11-15"));
            Assert.That(_run.LevelMap.ShibaRect.gameObject.activeSelf, Is.False, "the Shiba stays on its own page");
            Assert.That(_run.LevelMap.Selected, Is.EqualTo(7), "turning a page keeps the selection");
            _run.LevelMap.NextPage.onClick.Invoke();
            Assert.That(_run.LevelMap.PageName, Is.EqualTo("LEVELS 16-20"));
            Assert.That(_run.LevelMap.NextPage.gameObject.activeSelf, Is.False, "the last page");
            for (int i = 0; i < 3; i++) _run.LevelMap.PrevPage.onClick.Invoke();
            Assert.That(_run.LevelMap.Page, Is.Zero);
            Assert.That(_run.LevelMap.PrevPage.gameObject.activeSelf, Is.False, "the first page");

            _run.LevelMap.Card(8).onClick.Invoke(); // turns to its page
            Assert.That(_run.LevelMap.Page, Is.EqualTo(1));
            Assert.That(_run.LevelMap.Selected, Is.EqualTo(8));
            _run.LevelMap.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(8));
        }

        [UnityTest]
        public IEnumerator LevelMap_PageArrows_ClearOfCoinsAndPanel()
        {
            _boot.Settings.Unlock(Levels.Count);
            _run.LevelMap.Show();
            yield return null;
            _run.LevelMap.NextPage.onClick.Invoke();
            var panel = World((RectTransform)_run.LevelMap.PlayButton.transform.parent);
            foreach (var arrow in new[] { _run.LevelMap.PrevPage, _run.LevelMap.NextPage })
            {
                var a = World((RectTransform)arrow.transform);
                Assert.That(a.Overlaps(panel), Is.False, $"{arrow.name} clear of the panel");
                for (int l = 6; l <= 10; l++)
                    Assert.That(a.Overlaps(World((RectTransform)_run.LevelMap.Card(l).transform)), Is.False, $"{arrow.name} clear of coin {l}");
            }
            var prev = World((RectTransform)_run.LevelMap.PrevPage.transform);
            var next = World((RectTransform)_run.LevelMap.NextPage.transform);
            Assert.That(prev.center.y, Is.EqualTo(next.center.y).Within(0.01f), "the arrows line up");
            Assert.That(prev.center.x, Is.LessThan(next.center.x));
        }

        [UnityTest]
        public IEnumerator Fix_AfterAWin_TheMapOffersTheNextLevel_NotAContinue()
        {
            yield return Finish(won: true);
            _run.LevelMap.Show();
            yield return null;
            Assert.That(_run.LevelMap.Selected, Is.EqualTo(2), "the level the win opened");
            Assert.That(_run.LevelMap.IsCurrent(2), Is.True);
            Assert.That(_run.LevelMap.PlayLabel, Is.EqualTo("PLAY"), "the finished run cannot be continued");
            _run.LevelMap.PlayButton.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Level, Is.EqualTo(2));
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
        }

        [UnityTest]
        public IEnumerator Playtest_CurrentLevelShowsItsStars_ShibaCoversNoOtherCoin()
        {
            _boot.Settings.Unlock(5);
            for (int l = 1; l <= 4; l++) _boot.Settings.RecordStars(l, 2);
            _boot.PlayLevel(4);
            yield return null;
            _run.LevelMap.Show();
            yield return null;
            Assert.That(_run.LevelMap.IsCurrent(4), Is.True);
            Assert.That(_run.LevelMap.StarsShown(4), Is.True, "user: the current level must show its stars too");
            Assert.That(_run.LevelMap.CurrentTagShown, Is.False, "the Shiba + glow mark it; no CURRENT label over the stars");
            var shiba = World(_run.LevelMap.ShibaRect);
            var coin = World((RectTransform)_run.LevelMap.Card(4).transform);
            Assert.That(shiba.center.x, Is.InRange(coin.xMin, coin.xMax), "user: the Shiba sits ON its coin");
            Assert.That(shiba.yMin, Is.InRange(coin.yMin, coin.yMax), "its feet on the coin");
            // M32 (review: the Shiba hid the "1"): the coin's face — where its number is — stays clear (bottom tenth = feet).
            var face = new Rect(coin.x + coin.width * 0.3f, coin.y + coin.height * 0.3f, coin.width * 0.4f, coin.height * 0.4f);
            var body = new Rect(shiba.x, shiba.y + shiba.height * 0.1f, shiba.width, shiba.height * 0.9f);
            Assert.That(body.Overlaps(face), Is.False, "the coin's number shows");
            var stage = ((RectTransform)_run.LevelMap.transform.parent).rect.size;
            if (stage.x / stage.y > 0.8f) yield break; // the landscape test window squeezes the map; phones are checked by DeviceGallery shots
            float shibaClear = shiba.height * 0.1f; // the bottom tenth (feet/tail) may overlap the coin's own rim only
            shiba = new Rect(shiba.x, shiba.y + shibaClear, shiba.width, shiba.height - shibaClear);
            Assert.That(Mathf.Abs(shiba.center.x - coin.center.x), Is.LessThan(coin.width * 0.2f), "sitting in the middle of its coin");
            for (int l = 1; l <= LevelMapPanel.PerPage; l++)
            {
                if (l == 4) continue;
                Assert.That(shiba.Overlaps(World((RectTransform)_run.LevelMap.Card(l).transform)), Is.False, $"the Shiba does not cover coin {l}");
                Assert.That(shiba.Overlaps(World(_run.LevelMap.StarsRect(l))), Is.False, $"…nor its stars");
            }
        }

        // M38 (user): tap a level and the Shiba hops over and sits on it; a locked level keeps it where it is.
        [UnityTest]
        public IEnumerator TapALevel_TheShibaHopsOntoIt()
        {
            Juice.ReduceMotion = false;
            _boot.Settings.Unlock(3);
            _run.LevelMap.Show();
            yield return null;
            var shiba = _run.LevelMap.ShibaRect;
            var coin1 = World((RectTransform)_run.LevelMap.Card(1).transform);
            Assert.That(World(shiba).center.x, Is.InRange(coin1.xMin, coin1.xMax), "starts on the current level");
            Vector2 start = World(shiba).center;
            var coin3 = World((RectTransform)_run.LevelMap.Card(3).transform);

            _run.LevelMap.Card(3).onClick.Invoke();
            Assert.That(_run.LevelMap.ShibaHopping, Is.True);
            yield return new WaitForSecondsRealtime(LevelMapPanel.HopTime * 0.5f);
            var mid = World(shiba).center;
            float line = Mathf.Lerp(start.y, _run.LevelMap.ShibaSeatWorld(3).center.y, 0.5f);
            float tall = _run.LevelMap.ShibaSeatWorld(3).height;
            Assert.That(mid.y, Is.GreaterThan(line + tall * 0.2f), "it jumps: well above the straight line half-way");
            yield return new WaitForSecondsRealtime(LevelMapPanel.HopTime + 0.3f);
            Assert.That(_run.LevelMap.ShibaHopping, Is.False);
            Assert.That(World(shiba).center.x, Is.InRange(coin3.xMin, coin3.xMax), "sits on level 3");
            Assert.That(shiba.localScale, Is.EqualTo(Vector3.one), "the landing squash is over");

            var before = World(shiba).center;
            _run.LevelMap.Card(5).onClick.Invoke(); // locked
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(World(shiba).center, Is.EqualTo(before), "a locked level: it stays");

            Juice.ReduceMotion = true;
            _run.LevelMap.Card(2).onClick.Invoke();
            var coin2 = World((RectTransform)_run.LevelMap.Card(2).transform);
            Assert.That(World(shiba).center.x, Is.InRange(coin2.xMin, coin2.xMax), "Reduce Motion: there at once");
            Juice.ReduceMotion = false;
        }

        static Rect World(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }

    }
}
