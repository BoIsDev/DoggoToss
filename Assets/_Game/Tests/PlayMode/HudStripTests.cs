using System.Collections;
using System.Linq;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    public class HudStripTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;

        IEnumerator Load(bool tutorialDone)
        {
            SettingsTests.ResetPrefs(tutorialDone);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c); // min/max: a mirrored (negative scale) rect swaps its corners
            float x0 = Mathf.Min(c[0].x, c[2].x), x1 = Mathf.Max(c[0].x, c[2].x);
            float y0 = Mathf.Min(c[0].y, c[2].y), y1 = Mathf.Max(c[0].y, c[2].y);
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        static Rect Shrink(Rect r) => Rect.MinMaxRect(r.xMin + 0.01f, r.yMin + 0.01f, r.xMax - 0.01f, r.yMax - 0.01f);

        [UnityTest]
        public IEnumerator Hud_PillsFitAndDoNotOverlap()
        {
            yield return Load(true);
            var hud = _screen.Hud;
            var stage = WorldRect(_screen.Stage);
            var pills = new[] { hud.HpPill, hud.WavePill, hud.WalletPill, (RectTransform)hud.SettingsButton.transform }.Select(WorldRect).ToArray();
            foreach (var p in pills) Assert.That(p.xMin >= stage.xMin - 0.01f && p.xMax <= stage.xMax + 0.01f, Is.True, "inside the screen");
            for (int i = 0; i < pills.Length; i++)
                for (int j = i + 1; j < pills.Length; j++)
                    Assert.That(Shrink(pills[i]).Overlaps(Shrink(pills[j])), Is.False, $"pill {i} overlaps pill {j}");
            Assert.That(hud.HpText, Does.Contain("100/100"));
        }

        [UnityTest]
        public IEnumerator Hud_SquareIsHelpInPrepare_PauseInBattle()
        {
            yield return Load(true);
            var hud = _screen.Hud;
            Assert.That(hud.SettingsButton.gameObject.activeInHierarchy, Is.True);
            var corner = WorldRect((RectTransform)hud.SettingsButton.transform).center;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(hud.SettingsButton.gameObject.activeInHierarchy, Is.False);
            Assert.That(hud.PauseButton.gameObject.activeInHierarchy, Is.True);
            Assert.That(WorldRect((RectTransform)hud.PauseButton.transform).center, Is.EqualTo(corner),
                "pause takes the square's corner, like the demo");
        }

        [UnityTest]
        public IEnumerator Preview_ShowsWaveAndEnemyIcons()
        {
            yield return Load(true);
            var codes = _boot.Flow.CurrentWave.SpawnCodes.Distinct().ToArray();
            Assert.That(_run.PreviewIconCount, Is.EqualTo(codes.Length));
            Assert.That(_run.PreviewText.text, Does.Contain("Wave 1"));
            Assert.That(_run.PreviewSummary, Does.Contain("Blue Slime"), "full list still available");
        }

        [UnityTest]
        public IEnumerator DetailAndBubble_StayInInfoStrip()
        {
            yield return Load(false);
            var bagTop = WorldRect(_screen.Backpack.Rect).yMax + LayoutMath.PanelPad * WorldRect(_screen.Backpack.Rect).height / _screen.Backpack.Rect.rect.height;
            var bubble = WorldRect((RectTransform)_run.Tutorial.transform.Find("Bubble"));
            Assert.That(bubble.yMin, Is.GreaterThanOrEqualTo(bagTop - 0.01f), "tutorial bubble above the backpack");
            _run.Shop.Hover(0, true); // shop info shows on hover / long press
            yield return null;
            var detail = WorldRect((RectTransform)_screen.Detail.transform);
            Assert.That(detail.yMin, Is.GreaterThanOrEqualTo(bagTop - 0.01f), "detail never covers the backpack");
        }
    
        [UnityTest]
        public IEnumerator Preview_IconsSitRightOfTheLabel_CountsVisible()
        {
            yield return Load(true);
            var label = WorldRect((RectTransform)_run.PreviewText.transform);
            float lastRight = label.xMax - 0.01f;
            for (int i = 0; i < _run.PreviewIconCount; i++)
            {
                var icon = WorldRect(_run.PreviewIconRect(i));
                var count = WorldRect(_run.PreviewCountRect(i));
                Assert.That(icon.xMin, Is.GreaterThanOrEqualTo(lastRight), $"icon {i} drawn after what precedes it");
                Assert.That(count.xMin, Is.GreaterThanOrEqualTo(icon.xMax - 0.01f), $"count {i} right of its icon");
                lastRight = count.xMax - 0.01f;
            }
        }
    
        [UnityTest]
        public IEnumerator Battle_PausedShowsSettings()
        {
            yield return Load(true);
            var hud = _screen.Hud;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(hud.SettingsButton.gameObject.activeInHierarchy, Is.False, "running battle: only pause");
            hud.PauseButton.onClick.Invoke();
            _run.Battle.Sync(_boot.Flow.Battle);
            yield return null;
            Assert.That(_run.Paused, Is.True);
            Assert.That(hud.SettingsButton.gameObject.activeInHierarchy, Is.True, "paused: settings reachable (mute, reduce motion)");
            var s = WorldRect((RectTransform)hud.SettingsButton.transform);
            Assert.That(Shrink(s).Overlaps(Shrink(WorldRect((RectTransform)hud.PauseButton.transform))), Is.False);
        }

        [UnityTest]
        public IEnumerator BossBar_BelowTheHud()
        {
            yield return Load(true);
            _run.BattleButton.onClick.Invoke();
            yield return null;
            var bar = WorldRect(_run.Battle.BossBarRect);
            var hp = WorldRect(_screen.Hud.HpPill);
            Assert.That(bar.yMax, Is.LessThanOrEqualTo(hp.yMin - 0.01f), "boss bar not hidden under the HUD pills");
            // Mac playtest e0b02bc: the bar sat on top of the DEV / 1x buttons.
            var speed = WorldRect((RectTransform)_screen.Hud.transform.Find("Speed"));
            var dev = WorldRect((RectTransform)_screen.Hud.DevButton.transform);
            Assert.That(bar.yMax, Is.LessThanOrEqualTo(Mathf.Min(speed.yMin, dev.yMin) - 0.01f), "boss bar below the speed / DEV row");
        }
    }
}
