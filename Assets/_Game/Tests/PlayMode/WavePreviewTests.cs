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
        public IEnumerator Wave2_SeenKindsInColour_OnlyTheMonkeyIsNew()
        {
            Flow.Run.Hp = 100000;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 180 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            _run.FinishClearHold(); // M35: past the field's beat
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
        public IEnumerator Panel_HidesInBattle()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_run.WavePanel.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator ElevenKinds_AllShownInThePopup_NoPlusK()
        {
            yield return null;
            var p = _run.WavePanel;
            var codes = "RMCAQTOPIFK".ToCharArray(); // Last Stand, wave 5: eleven kinds
            p.Show(5, codes, codes.Select(_ => 2).ToArray(), 0, c => false, c => Flow.Balance.Enemy(c).Name);
            p.Expand();
            yield return null;
            Assert.That(p.SlotCount, Is.EqualTo(11), "M18: every kind, no '+k'");
            var dim = World(p.Dim.rectTransform);
            var st = World((RectTransform)_screen.Stage);
            Assert.That(p.Dim.color.a, Is.GreaterThan(0.4f), "the screen behind dims");
            Assert.That(dim.width, Is.GreaterThanOrEqualTo(st.width - 0.01f), $"dim covers the screen: {dim} vs {st}");
            Assert.That(dim.height, Is.GreaterThanOrEqualTo(st.height - 0.01f), $"dim covers the screen: {dim} vs {st}");
            Assert.That(p.MoreText, Is.Empty);
            var panel = World(p.PanelRect);
            var stage = World((RectTransform)_screen.Stage);
            Assert.That(panel.xMin >= stage.xMin - 0.01f && panel.xMax <= stage.xMax + 0.01f && panel.yMin >= stage.yMin - 0.01f && panel.yMax <= stage.yMax + 0.01f,
                Is.True, "the popup fits the screen");
            for (int i = 0; i < p.SlotCount; i++)
            {
                var r = World(p.SlotRect(i));
                Assert.That(r.xMin >= panel.xMin && r.xMax <= panel.xMax && r.yMin >= panel.yMin && r.yMax <= panel.yMax, Is.True, $"slot {i} inside the popup");
                var name = p.NameText(i);
                Assert.That(name.preferredWidth, Is.LessThanOrEqualTo(name.rectTransform.rect.width + 1f), $"'{name.text}' fits under its slot");
            }
        }

        [UnityTest]
        public IEnumerator SeenKindsInColourWithNames_UnseenAsNamelessSilhouettes()
        {
            Object.FindFirstObjectByType<Bootstrap>().Settings.MarkSeen('M');
            yield return null;
            var p = _run.WavePanel;
            var codes = new[] { 'B', 'M', 'A' };
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            p.Show(3, codes, new[] { 2, 2, 3 }, 0, c => !boot.Settings.HasSeen(c), c => Flow.Balance.Enemy(c).Name);
            Assert.That(p.IsSilhouette(1), Is.False, "the monkey was met before");
            Assert.That(p.NameText(1).text, Is.EqualTo("Monkey"));
            Assert.That(p.IsSilhouette(2), Is.True, "the bat never was");
            Assert.That(p.HasNewTag(2), Is.True);
            Assert.That(p.NameText(2).text, Is.EqualTo("???"));
        }

        [UnityTest]
        public IEnumerator NewTag_ShowsOnce_TheKingStaysASilhouetteButLosesNew()
        {
            // M50 (user): the King was shown NEW! in a preview, the run ended before it spawned, and the next preview
            // said NEW! again. Now the tag goes once the preview has been looked at; the "???" waits for a real meeting.
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            yield return null;
            var p = _run.WavePanel;
            var codes = new[] { 'R', 'K' };
            p.Show(5, codes, new[] { 3, 1 }, 0, c => !boot.Settings.HasSeen(c), c => Flow.Balance.Enemy(c).Name,
                c => !boot.Settings.HasNoticed(c));
            p.Expand();
            yield return null;
            Assert.That(p.HasNewTag(1), Is.True, "first time: NEW!");
            p.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.2f);
            Assert.That(boot.Settings.HasNoticed('K'), Is.True);
            Assert.That(boot.Settings.HasSeen('K'), Is.False, "not met: the collection keeps it hidden");
            Assert.That(PlayerPrefs.GetString(GameSettings.NoticedKey, ""), Does.Contain("K"), "kept for the next session");

            p.Show(5, codes, new[] { 3, 1 }, 0, c => !boot.Settings.HasSeen(c), c => Flow.Balance.Enemy(c).Name,
                c => !boot.Settings.HasNoticed(c));
            Assert.That(p.IsSilhouette(1), Is.True, "still a silhouette until met");
            Assert.That(p.HasNewTag(1), Is.False, "but no NEW! a second time");
            var again = GameSettings.Load(new PlayerPrefsStore());
            Assert.That(again.HasNoticed('K') && !again.HasSeen('K'), Is.True, "after a relaunch too");
        }

        [UnityTest]
        public IEnumerator EnemiesMetInBattle_AreRemembered()
        {
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            boot.Settings.Unlock(3);
            boot.PlayLevel(3); // M53: wave 1 brings a turtle
            yield return null;
            KitPopupTests.PickKit();
            Assert.That(boot.Settings.HasSeen('T'), Is.False);
            Flow.Run.Hp = 100000;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 180 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return null;
            Assert.That(boot.Settings.HasSeen('T'), Is.True);
            Assert.That(PlayerPrefs.GetString(GameSettings.SeenKey, ""), Does.Contain("T"), "saved for the next session (and the collection later)");
            _run.FinishClearHold(); // M53: the wave 2 panel is drawn once the clear beat is over
            for (float t = 0; t < 3f && !_run.WavePanel.Expanded; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(Flow.CurrentWave.SpawnCodes, Does.Contain("T"));
            int q = Enumerable.Range(0, _run.WavePanel.SlotCount).Where(i => _run.WavePanel.CodeAt(i) == 'T').DefaultIfEmpty(-1).First(); // M53: the panel's own order
            Assert.That(q, Is.GreaterThanOrEqualTo(0), "Shell Shock's wave 2 has a turtle too");
            Assert.That(_run.WavePanel.IsSilhouette(q), Is.False, "met in wave 1: in colour from wave 2 on");
        }

        [UnityTest]
        public IEnumerator SummonedChildren_DoNotCountAsMet()
        {
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            boot.Settings.Unlock(4);
            boot.PlayLevel(4); // wave 1: purple slimes that split
            yield return null;
            KitPopupTests.PickKit();
            Flow.Run.Hp = 100000;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 180 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return null;
            Assert.That(boot.Settings.HasSeen('P'), Is.True);
            Assert.That(boot.Settings.HasSeen('p'), Is.False, "a split child is not a kind of its own for the collection");
        }

        [UnityTest]
        public IEnumerator ThreatLine_WaitsUntilThePopupHasFolded()
        {
            yield return null;
            _run.WavePanel.CloseTap();
            yield return null;
            Assert.That(_run.ThreatText.gameObject.activeInHierarchy, Is.False, "not under the panel while it flies to its badge");
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            Assert.That(_run.ThreatText.gameObject.activeInHierarchy, Is.True);
        }


        /// <summary>The Flow plaque has a bone on top: the plank (where text belongs) is ~27%–92% of its height.</summary>
        static void AssertOnThePlank(RectTransform plaque, RectTransform text, string what)
        {
            var p = World(plaque);
            var t = World(text);
            float fromTop = (p.yMax - t.center.y) / p.height; // world y grows upwards
            Assert.That(fromTop, Is.InRange(0.54f, 0.64f), $"{what}: text centre at {fromTop:P0} of the plaque — should sit on the plank, under the bone");
        }

        [UnityTest]
        public IEnumerator PlaqueTitles_SitOnThePlank_NotUnderTheBone()
        {
            yield return null;
            var p = _run.WavePanel;
            AssertOnThePlank((RectTransform)p.TitleText.transform.parent, (RectTransform)p.TitleText.transform, "popup WAVE n");
            p.CloseTap();
            yield return new WaitForSecondsRealtime(WavePreviewPanel.ShrinkSeconds + 0.15f);
            AssertOnThePlank((RectTransform)p.Badge.transform, p.BadgeTextRect, "corner badge");
            _run.LevelMap.Show();
            yield return null;
            // M25 (mockup): two lines on the plank — "DOGGO TOSS" over "LEVEL SELECT".
            var plaque = World(_run.LevelMap.TitleRect.parent as RectTransform);
            var title = World(_run.LevelMap.TitleRect);
            float fromTop = (plaque.yMax - title.center.y) / plaque.height;
            Assert.That(fromTop, Is.InRange(0.5f, 0.8f), "LEVEL SELECT on the plank's lower half");
            Assert.That(title.yMax, Is.LessThanOrEqualTo(plaque.yMax - plaque.height * 0.27f + 0.01f), "under the bone");
        }


        [UnityTest]
        public IEnumerator CountText_SitsRightOfThePawOnTheChip()
        {
            yield return null;
            var p = _run.WavePanel;
            for (int i = 0; i < p.SlotCount; i++)
            {
                var slot = World(p.RingRect(i));
                var count = World(p.ChipRect(i));
                // enemy-ring art: the chip spans ~16%–82% of the ring's width, its paw ~28%–43%; the count goes after the paw.
                Assert.That((count.xMin - slot.xMin) / slot.width, Is.GreaterThanOrEqualTo(0.43f), $"slot {i}: 'x{p.CountText(i)}' clear of the paw");
                Assert.That((count.xMax - slot.xMin) / slot.width, Is.LessThanOrEqualTo(0.84f), $"slot {i}: inside the chip");
                float fromTop = (slot.yMax - count.center.y) / slot.height;
                Assert.That(fromTop, Is.InRange(0.80f, 0.89f), $"slot {i}: on the chip's middle line");
            }
        }


        [UnityTest]
        public IEnumerator EnemyIcon_StaysInsideTheWoodenRing_AndTheBackingWrapsTheRing()
        {
            yield return null;
            var p = _run.WavePanel;
            for (int i = 0; i < p.SlotCount; i++)
            {
                var ring = World(p.RingRect(i));
                var icon = World(p.IconRect(i));
                var back = World(p.BackRect(i));
                // enemy-ring art (168x184): the cream disc is ~12%–87% wide, ~12%–72% tall.
                float l = (icon.xMin - ring.xMin) / ring.width, r = (icon.xMax - ring.xMin) / ring.width;
                float t = (ring.yMax - icon.yMax) / ring.height, b = (ring.yMax - icon.yMin) / ring.height;
                Assert.That(l >= 0.14f && r <= 0.85f && t >= 0.13f && b <= 0.71f, Is.True, $"slot {i}: icon {l:0.00}-{r:0.00} x {t:0.00}-{b:0.00} inside the ring's disc");
                // User: the tan backing must cover the whole ring (and so the icon).
                Assert.That(back.xMin <= ring.xMin && back.xMax >= ring.xMax && back.yMin <= ring.yMin && back.yMax >= ring.yMax, Is.True,
                    $"slot {i}: backing {back} wraps the ring {ring}");
            }
        }

    }
}
