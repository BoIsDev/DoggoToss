using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M10: the Flow "Option 2B" wave preview — WAVE n plaque, one slot per enemy kind with a count chip,
    /// first-time enemies as a dark silhouette with a NEW! tag (user request).</summary>
    public class WavePreviewTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        RunFlow Flow => _boot.Flow;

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

        static Rect World(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }

        [UnityTest]
        public IEnumerator Wave1_EveryKindIsNew_SilhouettesWithNewTags()
        {
            yield return null;
            var p = _run.WavePanel;
            Assert.That(p.gameObject.activeInHierarchy, Is.True);
            Assert.That(p.Title, Is.EqualTo("WAVE 1"));
            var kinds = Flow.CurrentWave.SpawnCodes.Distinct().ToArray();
            Assert.That(p.SlotCount, Is.EqualTo(kinds.Length));
            for (int i = 0; i < p.SlotCount; i++)
            {
                int n = Flow.CurrentWave.SpawnCodes.Count(c => c == kinds[i]);
                Assert.That(p.CountText(i), Is.EqualTo("x" + n));
                Assert.That(p.IsSilhouette(i) && p.HasNewTag(i), Is.True, $"slot {i}: never seen before");
            }
        }

        [UnityTest]
        public IEnumerator Wave2_SeenKindsInColour_OnlyTheMonkeyIsNew()
        {
            Flow.Run.Hp = 100000;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 180 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            var p = _run.WavePanel;
            Assert.That(p.Title, Is.EqualTo("WAVE 2"));
            var kinds = Flow.CurrentWave.SpawnCodes.Distinct().ToArray();
            for (int i = 0; i < p.SlotCount; i++)
            {
                bool monkey = kinds[i] == 'M';
                Assert.That(p.IsSilhouette(i), Is.EqualTo(monkey), $"slot {i} ({kinds[i]})");
                Assert.That(p.HasNewTag(i), Is.EqualTo(monkey), $"slot {i} ({kinds[i]})");
            }
        }

        [UnityTest]
        public IEnumerator Panel_SitsBetweenHudAndBag_SlotsInOneRow()
        {
            yield return null;
            var p = _run.WavePanel;
            var panel = World((RectTransform)p.transform);
            var hud = World((RectTransform)_screen.Hud.transform);
            var stats = World((RectTransform)_run.StatsBar.transform);
            Assert.That(panel.yMax, Is.LessThanOrEqualTo(hud.yMin + 0.01f), "under the HUD");
            Assert.That(panel.yMin, Is.GreaterThanOrEqualTo(stats.yMax - 0.01f), "above the bag's stats row");
            float lastRight = float.MinValue;
            for (int i = 0; i < p.SlotCount; i++)
            {
                var s = World(p.SlotRect(i));
                Assert.That(s.xMin, Is.GreaterThanOrEqualTo(lastRight - 0.01f), $"slot {i} after the previous one");
                Assert.That(s.xMin >= panel.xMin - 0.01f && s.xMax <= panel.xMax + 0.01f, Is.True, $"slot {i} inside the frame");
                lastRight = s.xMax;
            }
        }

        [UnityTest]
        public IEnumerator Panel_HidesInBattle()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_run.WavePanel.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator TenKinds_TrimmedRowAndPlusK_StayInsideTheFrame()
        {
            yield return null;
            var p = _run.WavePanel;
            var codes = "BRMCQATOFI".ToCharArray(); // a late wave: ten kinds
            p.Layout(24f, 200f, 1032f, LayoutMath.PreviewHeight); // a 1080-wide phone: where the row overflowed
            int fit = WavePreviewPanel.Fits(1032f, LayoutMath.PreviewHeight, codes.Length);
            var shown = codes.Take(fit).ToArray();
            p.Show(5, shown, shown.Select(_ => 2).ToArray(), codes.Length - fit, c => false);
            yield return null;
            var panel = World((RectTransform)p.transform);
            float unit = panel.width / ((RectTransform)p.transform).rect.width;
            float left = panel.xMin + WavePreviewPanel.Rim * unit, right = panel.xMax - WavePreviewPanel.Rim * unit;
            for (int i = 0; i < p.SlotCount; i++)
            {
                var s = World(p.SlotRect(i));
                Assert.That(s.xMin >= left - 0.01f && s.xMax <= right + 0.01f, Is.True, $"slot {i} inside the wooden rim");
            }
            Assert.That(p.MoreText, Is.EqualTo("+" + (codes.Length - fit)));
            var more = World(p.MoreRect);
            Assert.That(more.xMax, Is.LessThanOrEqualTo(right + 0.01f), "+k inside the rim");
        }

        [UnityTest]
        public IEnumerator FirstRunTutorial_LeavesTheWavePreviewVisible()
        {
            SettingsTests.ResetPrefs(tutorialDone: false);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            Assert.That(_run.Tutorial.IsShown, Is.True);
            yield return null;
            var bubble = World((RectTransform)_run.Tutorial.transform.Find("Bubble"));
            for (int i = 0; i < _run.WavePanel.SlotCount; i++)
                Assert.That(bubble.Overlaps(World(_run.WavePanel.SlotRect(i))), Is.False, $"slot {i} (NEW!) visible during the tutorial");
        }
    }
}
