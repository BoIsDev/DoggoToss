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
    /// <summary>M7 review minors 1–6: drums on Defeat, reroll+buy, battle mid-flip, label bounds, effects over HP bars, heartbeat when paused.</summary>
    public class M7MinorTests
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
        public void TearDown()
        {
            Juice.ReduceMotion = false;
            SettingsTests.ClearPrefs();
        }

        IEnumerator StartPaused()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            _run.Paused = true;
        }

        [UnityTest]
        public IEnumerator Defeat_WithKingAlive_StopsTheDrums()
        {
            Flow.Run.Hp = 1;
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('K', 0.1f, 1);
            Flow.Battle.DebugPlaceEnemy('C', 0.98f, 0);
            _run.StepTicks(1);
            Assert.That(AudioPlayer.BossDrums, Is.True);
            for (int i = 0; i < 3000 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(AudioPlayer.BossDrums, Is.False, "no drums under the result");
        }

        [UnityTest]
        public IEnumerator RerollThenBuy_LeavesCardsInPlace()
        {
            Flow.Run.Coins = 60;
            var card = (RectTransform)_run.Shop.CardButton(0).transform;
            var rest = card.anchoredPosition;
            _run.Shop.RerollButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f); // the SOLD pop (0.3 s) ends after the flip (0.48 s)
            _run.Shop.CardButton(0).onClick.Invoke();
            _screen.Detail.BuyButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(card.localScale.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(card.anchoredPosition.x, Is.EqualTo(rest.x).Within(0.5f), "the SOLD pop must not keep a mid-flip offset");
        }

        [UnityTest]
        public IEnumerator BattleMidFlip_CardsComeBackFlat()
        {
            Flow.Run.Coins = 60;
            _run.Shop.RerollButton.onClick.Invoke();
            yield return null;
            yield return null;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            for (int i = 0; i < 3; i++)
                Assert.That(_run.Shop.CardButton(i).transform.localScale.x, Is.EqualTo(1f).Within(1e-4f), $"card {i}");
        }

        static (string text, Rect rect)[] Live(FloatingTextPool pool) =>
            pool.GetComponentsInChildren<Text>().Where(t => t.text.Length > 0).Select(t =>
            {
                var c = (Vector2)pool.transform.InverseTransformPoint(t.rectTransform.position);
                float w = t.preferredWidth * t.rectTransform.localScale.x, h = t.fontSize * t.rectTransform.localScale.y;
                return (t.text, new Rect(c.x - w / 2f, c.y - h / 2f, w, h));
            }).ToArray();

        [UnityTest]
        public IEnumerator Labels_StayInsideTheField_ForTheirWholeRise()
        {
            yield return StartPaused();
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            var field = ((RectTransform)pool.transform).rect;
            for (int i = 0; i < 8; i++) pool.ShowHit(3000 + i * 5, 50 + i, true, new Vector2(500f, -field.yMin - 20f)); // at the bottom edge
            yield return null;
            foreach (var b in Live(pool))
                Assert.That(b.rect.yMin, Is.GreaterThanOrEqualTo(field.yMin - 1f), $"'{b.text}' below the field");
            pool.Clear();
            for (int i = 0; i < 4; i++) pool.ShowHit(4000 + i * 5, 60 + i, false, new Vector2(300f + i * 150f, 0f)); // at the top
            yield return new WaitForSecondsRealtime(0.6f); // late in their rise
            foreach (var b in Live(pool))
                Assert.That(field.yMax - b.rect.yMax, Is.GreaterThanOrEqualTo(FloatingTextPool.MinTop - 1f), $"'{b.text}' rose into the HUD row");
        }

        static int TopIndex(Transform t, Transform root)
        {
            while (t.parent != root) t = t.parent;
            return t.GetSiblingIndex();
        }

        [UnityTest]
        public IEnumerator EnemyHpBars_DrawOverEffects_UnderNumbers()
        {
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            _run.StepTicks(1);
            var view = _run.Battle.ViewOfEnemy(Flow.Battle.Enemy(slot).Id);
            var root = _run.Battle.transform;
            int bar = TopIndex(view.HpBar, root);
            Assert.That(view.HpBar.gameObject.activeInHierarchy, Is.True);
            Assert.That(bar, Is.GreaterThan(TopIndex(_run.Battle.Impacts.transform, root)), "stars");
            Assert.That(bar, Is.GreaterThan(TopIndex(_run.Battle.Particles.transform, root)), "sparkles");
            Assert.That(bar, Is.GreaterThan(TopIndex(root.Find("Banner"), root)), "banner");
            Assert.That(bar, Is.LessThan(TopIndex(_run.Battle.GetComponentInChildren<FloatingTextPool>().transform, root)), "numbers stay on top");
        }

        [UnityTest]
        public IEnumerator Heartbeat_RestsWhilePaused()
        {
            Flow.Run.Hp = 20;
            yield return StartPaused();
            Assert.That(_screen.Hud.Heartbeat, Is.False, "paused: no lub-dub");
            _run.Paused = false;
            Assert.That(_screen.Hud.Heartbeat, Is.True);
        }
    }
}
