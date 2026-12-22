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
    /// <summary>M57: tossed kills, the combo counter, the HP trail, the swinging held piece and the merge hints.</summary>
    public class M57FeelTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        DragController _drag;
        int _lastEnemy = -1;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Juice.ReduceMotion = false;
            Haptics.Reset();
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
            _drag = _screen.GetComponent<DragController>();
        }

        [TearDown]
        public void TearDown()
        {
            Juice.ReduceMotion = false;
            Haptics.Reset();
            SettingsTests.ClearPrefs();
        }

        IEnumerator StartPaused()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            _run.Paused = true;
        }

        bool StepUntil(CombatEventType type, int maxTicks = 3000)
        {
            var sim = _boot.Flow.Battle;
            for (int i = 0; i < maxTicks && _boot.Flow.Phase == RunPhase.Battle; i++)
            {
                _run.StepTicks(1);
                for (int k = 0; k < sim.EventCount; k++)
                    if (sim.Event(k).Type == type) { _lastEnemy = sim.Event(k).EnemyId; return true; }
            }
            return false;
        }

        void WeakenAll()
        {
            var sim = _boot.Flow.Battle;
            for (int s = 0; s < sim.EnemyCapacity; s++) if (sim.Enemy(s).Alive) sim.DebugSetHp(s, 1);
        }

        static Vector2 Middle(RectTransform rt) => rt.TransformPoint(rt.rect.center);

        [UnityTest]
        public IEnumerator Kill_TossesTheEnemyAwayFromDoggo_ThenTheViewIsCleanForReuse()
        {
            yield return StartPaused();
            int slot = _boot.Flow.Battle.DebugPlaceEnemy('B', 0.4f, 1);
            int id = _boot.Flow.Battle.Enemy(slot).Id;
            _run.StepTicks(1);
            var v = _run.Battle.ViewOfEnemy(id);
            WeakenAll();
            Vector2 at = default;
            for (int i = 0; i < 3000 && _run.Battle.ViewOfEnemy(id) != null; i++) { at = Middle(v.Rect); _run.StepTicks(1); }
            Assert.That(v.Dying, Is.True, "beaten, not leaked");
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(v.Dying, Is.True);
            Assert.That(Middle(v.Rect).x, Is.GreaterThan(at.x), "away from Doggo");
            Assert.That(Middle(v.Rect).y, Is.GreaterThan(at.y), "and up");
            Assert.That(Quaternion.Angle(v.Rect.localRotation, Quaternion.identity), Is.GreaterThan(20f), "tumbling");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(v.Dying, Is.False);
            Assert.That(v.Rect.localRotation, Is.EqualTo(Quaternion.identity), "upright for the next enemy");
            Assert.That(v.Rect.localScale, Is.EqualTo(Vector3.one));
        }

        [UnityTest]
        public IEnumerator Combo_ShowsFromTheThirdQuickKill_AndFades()
        {
            yield return StartPaused();
            int kills = 0;
            for (int i = 0; i < 5; i++) _boot.Flow.Battle.DebugPlaceEnemy('B', 0.4f, 1);
            while (kills < BattleView.ComboFrom)
            {
                WeakenAll();
                Assert.That(StepUntil(CombatEventType.Kill), Is.True);
                var sim = _boot.Flow.Battle;
                for (int k = 0; k < sim.EventCount; k++) if (sim.Event(k).Type == CombatEventType.Kill) kills++;
                if (kills < BattleView.ComboFrom) Assert.That(_run.Battle.ComboText, Is.Empty, "one or two kills are no combo");
            }
            Assert.That(_run.Battle.ComboText, Is.EqualTo($"x{kills}!"));
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(_run.Battle.ComboText, Is.Empty, "gone when the streak is over");
        }

        [UnityTest]
        public IEnumerator HpTrail_LagsBehindAHit_ThenDrains()
        {
            yield return StartPaused();
            int slot = _boot.Flow.Battle.DebugPlaceEnemy('T', 0.3f, 1);
            _run.StepTicks(1);
            var v = _run.Battle.ViewOfEnemy(_boot.Flow.Battle.Enemy(slot).Id);
            Assert.That(v.HpTrail, Is.EqualTo(1f).Within(1e-3f));
            _boot.Flow.Battle.DebugSetHp(slot, _boot.Flow.Battle.Enemy(slot).MaxHp / 2);
            _run.StepTicks(0);
            Assert.That(v.HpTrail, Is.GreaterThan(0.9f), "the lost half still shows");
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { _run.StepTicks(0); yield return null; }
            Assert.That(v.HpTrail, Is.EqualTo(0.5f).Within(0.02f), "drained to the real HP");
        }

        (int stash, int bag) TwinTennis()
        {
            var extra = _screen.Service.AddToStash(_screen.Run.Balance.Item("tennis-ball"));
            return (extra.Uid, _screen.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid);
        }

        Vector2 ScreenCenter(RectTransform rt) => RectTransformUtility.WorldToScreenPoint(
            _screen.GetComponentInParent<Canvas>().rootCanvas.worldCamera, rt.TransformPoint(rt.rect.center));

        [UnityTest]
        public IEnumerator Drag_Swings_HintsTheTwin_AndLeavesEverythingExactlyAtRest()
        {
            var (held, twin) = TwinTennis();
            yield return new WaitForSecondsRealtime(0.5f);
            var hv = _screen.ViewOf(held).Rect;
            var tv = _screen.ViewOf(twin).Rect;
            var twinAt = tv.anchoredPosition;
            var heldAt = hv.anchoredPosition;
            var p = ScreenCenter(_screen.ViewOf(held).FirstTile);
            _drag.Begin(held, 0, p);
            Assert.That(_drag.MergeHints, Is.EqualTo(1));
            float lean = 0f, grow = 1f;
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                p.x += Screen.width * 1f * Time.unscaledDeltaTime;
                _drag.Move(0, p);
                yield return null;
                lean = Mathf.Min(lean, _drag.Lean);
                grow = Mathf.Max(grow, tv.localScale.x);
            }
            Assert.That(lean, Is.LessThan(-3f), "it trails behind the hand");
            Assert.That(lean, Is.GreaterThanOrEqualTo(-DragController.LeanMax));
            Assert.That(grow, Is.GreaterThan(1.02f), "the twin breathes");
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(_drag.Lean, Is.EqualTo(0f), "upright when the hand is still");
            _drag.Cancel();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(hv.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(Vector2.Distance(hv.anchoredPosition, heldAt), Is.LessThan(0.05f)); // units: the round trip through the transform rounds
            Assert.That(tv.localScale, Is.EqualTo(Vector3.one));
            Assert.That(Vector2.Distance(tv.anchoredPosition, twinAt), Is.LessThan(0.05f));
        }

        [UnityTest]
        public IEnumerator Drop_Puffs_AndBuzzesLight_MergeBuzzesMedium()
        {
            var (held, twin) = TwinTennis();
            yield return new WaitForSecondsRealtime(0.5f);
            var canvas = _screen.GetComponentInParent<Canvas>().rootCanvas;
            Vector2 lift = new Vector2(0f, DragController.LiftCells * _screen.Backpack.Cell * canvas.scaleFactor);

            int water = _screen.Run.Bag.Items.Concat(_screen.Run.Stash.Items).First(i => i.Def.Id == "water-balloon").Uid;
            var cell = ScreenCenter((RectTransform)_screen.Backpack.transform.Find("Cell33")) - lift;
            _drag.Begin(water, 0, ScreenCenter(_screen.ViewOf(water).FirstTile));
            _drag.Move(0, cell);
            _drag.End(0, cell);
            Assert.That(Haptics.Last, Is.EqualTo(HapticKind.Light));
            Assert.That(Haptics.Count, Is.EqualTo(1));
            Assert.That(_screen.Particles.ActiveCount, Is.GreaterThan(0), "dust where it lands");
            yield return new WaitForSecondsRealtime(0.5f);

            var onTwin = ScreenCenter(_screen.ViewOf(twin).FirstTile) - lift;
            _drag.Begin(held, 0, ScreenCenter(_screen.ViewOf(held).FirstTile));
            _drag.Move(0, onTwin);
            _drag.End(0, onTwin);
            Assert.That(_screen.ViewOf(held), Is.Null, "merged");
            Assert.That(Haptics.Last, Is.EqualTo(HapticKind.Medium));
        }

        [UnityTest]
        public IEnumerator AdButton_SaysWatchAd_InsideTheButton_AndSwitchesBack()
        {
            int coins = _boot.Flow.Run.Coins;
            _boot.Flow.Run.Coins = 0;
            _run.Shop.Refresh();
            yield return null;
            Assert.That(_run.Shop.RerollAd, Is.True);
            var title = _run.Shop.RerollTitle.GetComponent<UnityEngine.UI.Text>();
            Assert.That(title.text, Does.EndWith("AD"));
            Assert.That(title.preferredWidth, Is.LessThanOrEqualTo(title.rectTransform.rect.width + 0.5f), "fits the button");
            _boot.Flow.Run.Coins = coins;
            _run.Shop.Refresh();
            Assert.That(_run.Shop.RerollAd, Is.False);
            Assert.That(title.text, Is.Not.EqualTo("AD").And.Not.EqualTo("WATCH AD"));
        }

        [UnityTest]
        public IEnumerator ReduceMotion_NoSwing_NoHintPulse_NoPuff()
        {
            Juice.ReduceMotion = true;
            var (held, twin) = TwinTennis();
            yield return null;
            var p = ScreenCenter(_screen.ViewOf(held).FirstTile);
            _drag.Begin(held, 0, p);
            for (int i = 0; i < 20; i++)
            {
                p.x += 15f;
                _drag.Move(0, p);
                yield return null;
                Assert.That(_drag.Lean, Is.EqualTo(0f));
                Assert.That(_screen.ViewOf(twin).Rect.localScale, Is.EqualTo(Vector3.one));
            }
            _drag.Cancel();
        }
    }
}
