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
                Assert.That(price.resizeTextForBestFit, Is.True, $"card {i}: the price shrinks to its chip");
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
        public IEnumerator Preview_ShowsBig_ThenShrinksToTheBadge_TapsToggle()
        {
            yield return null;
            var p = _run.WavePanel;
            Assert.That(p.Expanded, Is.True, "a new wave opens big");
            Assert.That(p.Badge.gameObject.activeInHierarchy, Is.False);
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShowSeconds + WavePreviewPanel.ShrinkSeconds + 0.3f);
            Assert.That(p.Expanded, Is.False, "then it shrinks away");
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
    }
}
