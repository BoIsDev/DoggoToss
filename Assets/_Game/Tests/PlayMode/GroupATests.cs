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
    /// <summary>M11 group A (user feedback): shop text fits, bigger stats row, detail sized to its text, wave-1 slimes in
    /// colour, and the wave preview shown big first then shrinking into a corner badge.</summary>
    public class GroupATests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        RunFlow Flow => _boot.Flow;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Juice.ReduceMotion = false;
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() { Juice.ReduceMotion = false; SettingsTests.ClearPrefs(); }

        static Rect World(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }

        // 1) "10" broke into "1 / 0"; names sat on the icons.
        [UnityTest]
        public IEnumerator ShopPrices_StayOnOneLine_NamesClearTheIcon()
        {
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                var price = _run.Shop.PriceText(i);
                Assert.That(price.horizontalOverflow, Is.EqualTo(HorizontalWrapMode.Overflow), $"card {i}: a price never wraps");
                var chip = (RectTransform)price.transform.parent;
                Assert.That(price.preferredWidth, Is.LessThanOrEqualTo(chip.rect.width), $"card {i}: '{price.text}' fits inside its chip");
                var name = _run.Shop.NameText(i);
                if (name.text.Length == 0) continue;
                Assert.That(World((RectTransform)name.transform).Overlaps(World(_run.Shop.IconRect(i))), Is.False, $"card {i}: name clear of the icon");
            }
        }

        // 2) bigger stats row.
        [Test]
        public void StatsRow_IsTaller() => Assert.That(LayoutMath.StatsHeight, Is.GreaterThanOrEqualTo(80f));

        // 3) the detail panel is as tall as its text, still sitting on the stats row.
        [UnityTest]
        public IEnumerator Detail_FitsItsText()
        {
            yield return null;
            var tennis = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            _screen.Detail.Show(tennis.Uid);
            yield return null;
            var panel = (RectTransform)_screen.Detail.transform;
            float textH = LayoutUtility.GetPreferredHeight(_screen.Detail.BodyRect);
            Assert.That(panel.rect.height, Is.EqualTo(textH + 2 * ItemDetailPanel.Pad).Within(6f), "panel height follows the text");
            var stats = World((RectTransform)_run.StatsBar.transform);
            float unit = stats.height / LayoutMath.StatsHeight;
            Assert.That(World(panel).yMin - stats.yMax, Is.InRange(-0.01f, (LayoutMath.Gap + 1f) * unit), "still docked on the stats row");
        }

        // 4) wave 1's slimes are shown in colour (only later newcomers are hidden).
        [UnityTest]
        public IEnumerator Wave1_SlimesInColour()
        {
            yield return null;
            var p = _run.WavePanel;
            for (int i = 0; i < p.SlotCount; i++)
            {
                Assert.That(p.IsSilhouette(i), Is.False, $"slot {i}");
                Assert.That(p.HasNewTag(i), Is.False, $"slot {i}");
            }
        }

        // 5) big first, then it shrinks into the corner badge; the badge opens it again; a tap on it closes it.
        [UnityTest]
        public IEnumerator Preview_PopupStaysUntilTapped_ThenFoldsIntoTheBadge()
        {
            yield return null;
            var p = _run.WavePanel;
            Assert.That(p.Expanded, Is.True, "a new wave opens big");
            Assert.That(p.Badge.gameObject.activeInHierarchy, Is.False);
            yield return new WaitForSecondsRealtime(3.2f);
            Assert.That(p.Expanded, Is.True, "M18: a popup — it waits for the player (eleven kinds take time to read)");
            p.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.3f);
            Assert.That(p.Expanded, Is.False, "a tap folds it away");
            Assert.That(p.Badge.gameObject.activeInHierarchy, Is.True);
            Assert.That(p.BadgeText, Is.EqualTo("WAVE 1"));
            var badge = World((RectTransform)p.Badge.transform);
            var hud = World((RectTransform)_screen.Hud.transform);
            var stats = World((RectTransform)_run.StatsBar.transform);
            Assert.That(badge.yMax <= hud.yMin + 0.01f && badge.yMin >= stats.yMax - 0.01f, Is.True, "badge between the HUD and the bag");
            Assert.That(badge.center.x, Is.LessThan(hud.center.x), "left corner");
            p.Badge.onClick.Invoke();
            yield return null;
            Assert.That(p.Expanded, Is.True, "the badge opens it again");
            p.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.2f);
            Assert.That(p.Expanded, Is.False, "a tap sends it back");
        }

        [UnityTest]
        public IEnumerator ReduceMotion_ShrinksAtOnce()
        {
            Juice.ReduceMotion = true;
            yield return null;
            var p = _run.WavePanel;
            p.Badge.onClick.Invoke();
            p.CloseTap();
            yield return null;
            Assert.That(p.Expanded, Is.False);
            Assert.That(p.Badge.gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator FirstRunTutorial_DoesNotHideTheBigPreview()
        {
            SettingsTests.ResetPrefs(tutorialDone: false);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            Assert.That(_run.Tutorial.IsShown, Is.True);
            Assert.That(_run.WavePanel.Expanded, Is.True);
            Assert.That(_run.WavePanel.transform.GetSiblingIndex(), Is.GreaterThan(_run.Tutorial.transform.GetSiblingIndex()),
                "while big, the preview draws over the tutorial bubble");
            _run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.3f);
            var bubble = World((RectTransform)_run.Tutorial.transform.Find("Bubble"));
            Assert.That(bubble.Overlaps(World((RectTransform)_run.WavePanel.Badge.transform)), Is.False, "the badge leaves the bubble readable");
        }

        // ---- M12 (groups B–E)
        [UnityTest]
        public IEnumerator Settings_ReduceMotionHasItsOwnIcon_ReplayTutorialHiddenInBattle()
        {
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            var s = _run.Settings;
            var icon = s.ReduceMotionToggle.transform.parent.Find("Icon").GetComponent<Image>();
            Assert.That(icon.sprite, Is.Not.Null);
            Assert.That(icon.sprite, Is.Not.SameAs(KitArt.Popup("star")), "not the star any more");
            s.CloseButton.onClick.Invoke();
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            Assert.That(s.ReplayTutorial.gameObject.activeSelf, Is.False, "no dead button on the pause screen");
        }

        [UnityTest]
        public IEnumerator PreviewTag_StaysInsideThePanel()
        {
            yield return null;
            var p = _run.WavePanel;
            var panel = World(p.PanelRect);
            var tag = World(p.PreviewTagRect);
            Assert.That(tag.yMax, Is.LessThanOrEqualTo(panel.yMax + 30f), "on the frame's top edge");
            Assert.That(tag.xMax, Is.LessThanOrEqualTo(panel.xMax + 0.01f));
        }

        // ---- M12b (Windows review of evidence/m12)
        [UnityTest]
        public IEnumerator PreviewTag_LeavesTheWaveNumberReadable_ThreatHiddenWhileBig()
        {
            yield return null;
            var p = _run.WavePanel;
            Assert.That(p.Expanded, Is.True);
            Assert.That(World(p.PreviewTagRect).Overlaps(World((RectTransform)p.TitleText.transform.parent)), Is.False, "PREVIEW off the WAVE n plaque");
            Assert.That(_run.ThreatText.gameObject.activeInHierarchy, Is.False, "no text peeking out from under the big preview");
            p.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.3f);
            Assert.That(_run.ThreatText.gameObject.activeInHierarchy, Is.True, "back once it folds away");
        }

        [UnityTest]
        public IEnumerator ShopName_StaysInsideItsCard()
        {
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                var name = _run.Shop.NameText(i);
                name.text = "Chicken"; // as for a toy without kit art
                _run.Shop.Refresh();
                var card = World((RectTransform)_run.Shop.CardButton(i).transform);
                var nr = World((RectTransform)name.transform);
                Assert.That(nr.yMax, Is.LessThanOrEqualTo(card.yMax + 0.01f), $"card {i}: name inside the card");
                Assert.That(nr.yMin, Is.GreaterThanOrEqualTo(card.yMin - 0.01f));
            }
        }

        [UnityTest]
        public IEnumerator PausePopup_ShrinksWithoutReplayTutorial()
        {
            _run.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            float prepareH = _run.Settings.BodyHeight;
            _run.Settings.CloseButton.onClick.Invoke();
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            yield return null;
            Assert.That(_run.Settings.BodyHeight, Is.LessThan(prepareH - 60f), "no hole where Replay tutorial was");
        }

        [UnityTest]
        public IEnumerator ResultBody_FitsItsContent()
        {
            _run.Result.Show(new ResultInfo { Won = false, Title = "Defeat", Wave = 4, WaveCount = 5, Coins = 12, Cause = "Boar got through" });
            yield return null;
            float defeat = _run.Result.BodyHeight;
            _run.Result.Show(new ResultInfo { Won = true, Title = "Victory!", Wave = 5, WaveCount = 5, Stars = 3, Coins = 46, Kills = 60 });
            yield return null;
            Assert.That(defeat, Is.LessThan(_run.Result.BodyHeight), "Defeat has less to say: a shorter body");
            Assert.That(_run.Result.RewardCaptions, Is.EqualTo(new[] { "COINS", "DEFEATED", "WIN" }), "each reward says what it is");
        }

        [UnityTest]
        public IEnumerator BossBar_HasAFrame_BannerClearOfIt()
        {
            yield return null;
            Assert.That(_run.Battle.BossBarSprite, Is.Not.Null, "framed like the HUD's HP pill");
            Assert.That(BattleView.BannerCenterY - 55f, Is.GreaterThanOrEqualTo(BattleView.BossBarTop + 34f + 24f), "banner leaves air under the boss bar");
        }

        // ---- M12c
        [UnityTest]
        public IEnumerator DamageNumbers_KeepOffTheBossBanner()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            _run.Paused = true;
            _run.Battle.ShowBanner("Gorilla King!", 1.6f);
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            pool.ShowHit(4242, 49, true, new Vector2(540f, BattleView.BannerCenterY)); // right on the banner
            yield return null;
            var t = pool.GetComponentsInChildren<Text>().First(x => x.text.Length > 0);
            var c = (Vector2)pool.transform.InverseTransformPoint(t.rectTransform.position);
            float top = -c.y - t.fontSize * t.rectTransform.localScale.y / 2f; // y-down top edge in field units
            Assert.That(top, Is.GreaterThanOrEqualTo(BattleView.BannerCenterY + BattleView.BannerHalfHeight - 1f), "under the banner while it shows");
        }

        [UnityTest]
        public IEnumerator PausePopup_HugsItsRows()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            yield return null;
            var s = _run.Settings;
            float rows = 5 * SettingsPanel.RowHeight;
            Assert.That(s.BodyHeight, Is.LessThanOrEqualTo(rows + PopupFrame.Top + PopupFrame.Bottom + 40f), "no empty strip under Language");
        }
    }
}
