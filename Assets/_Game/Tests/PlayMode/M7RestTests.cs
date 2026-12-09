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
    /// <summary>M7 rest: C3 summon/split, D3 boss drums, E1–E5 prepare feel, and the Mac playtest's label/confetti fixes.</summary>
    public class M7RestTests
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

        bool StepUntilSpawn(char code, int maxTicks = 4000)
        {
            for (int i = 0; i < maxTicks && Flow.Phase == RunPhase.Battle; i++)
            {
                _run.StepTicks(1);
                for (int k = 0; k < Flow.Battle.EventCount; k++)
                {
                    ref readonly var e = ref Flow.Battle.Event(k);
                    if (e.Type == CombatEventType.Spawn && e.Code == code) return true;
                }
            }
            return false;
        }

        Vector3 WorldCenter(RectTransform rt) => rt.TransformPoint(rt.rect.center);

        // ---- Mac playtest: labels still fused ("46CRIT 97") when a number grew by merging.
        [UnityTest]
        public IEnumerator Labels_GrownByMerge_StayClearOfNeighbours()
        {
            yield return StartPaused();
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            var at = new Vector2(500f, 400f);
            pool.ShowHit(1001, 46, false, at);
            pool.ShowHit(1002, 5, false, at + new Vector2(40f, 0f));
            pool.ShowHit(1002, 92, true, at + new Vector2(40f, 0f)); // merges into "CRIT 97", much wider
            pool.Spawn("TIED!", at + new Vector2(20f, 0f), Color.white, 30);
            yield return null;
            var live = pool.GetComponentsInChildren<Text>().Where(t => t.text.Length > 0).ToList();
            Assert.That(live.Count, Is.EqualTo(3));
            var boxes = live.Select(t =>
            {
                var c = (Vector2)pool.transform.InverseTransformPoint(t.rectTransform.position);
                float w = t.preferredWidth * t.rectTransform.localScale.x, h = t.fontSize * t.rectTransform.localScale.y;
                return (t.text, rect: new Rect(c.x - w / 2f, c.y - h / 2f, w, h));
            }).ToList();
            for (int i = 0; i < boxes.Count; i++)
                for (int j = i + 1; j < boxes.Count; j++)
                    Assert.That(boxes[i].rect.Overlaps(boxes[j].rect), Is.False, $"'{boxes[i].text}' overlaps '{boxes[j].text}'");
        }

        // ---- Mac playtest 2: in a crowd, labels were pushed up into the HUD / DEV row.
        [UnityTest]
        public IEnumerator Labels_InACrowd_StayBelowTheHud_AndApart()
        {
            yield return StartPaused();
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            for (int i = 0; i < 6; i++) pool.ShowHit(2000 + i * 5, 80 + i, true, new Vector2(700f, 330f));
            yield return null;
            var live = pool.GetComponentsInChildren<Text>().Where(t => t.text.Length > 0).ToList();
            Assert.That(live.Count, Is.EqualTo(6));
            var boxes = live.Select(t =>
            {
                var c = (Vector2)pool.transform.InverseTransformPoint(t.rectTransform.position);
                float w = t.preferredWidth * t.rectTransform.localScale.x, h = t.fontSize * t.rectTransform.localScale.y;
                return (t.text, rect: new Rect(c.x - w / 2f, c.y - h / 2f, w, h));
            }).ToList();
            // UI space here is y-up: the label's top is rect.yMax; the HUD and its DEV row end FloatingTextPool.MinTop below the top.
            float top = ((RectTransform)pool.transform).rect.yMax;
            foreach (var b in boxes)
                Assert.That(top - b.rect.yMax, Is.GreaterThanOrEqualTo(FloatingTextPool.MinTop - 1f), $"'{b.text}' climbed into the HUD");
            for (int i = 0; i < boxes.Count; i++)
                for (int j = i + 1; j < boxes.Count; j++)
                    Assert.That(boxes[i].rect.Overlaps(boxes[j].rect), Is.False, $"'{boxes[i].text}' overlaps '{boxes[j].text}'");
        }

        // ---- Mac playtest: confetti covered the HUD (HP unreadable).
        [UnityTest]
        public IEnumerator Confetti_StaysBelowTheHud()
        {
            _run.Result.Show("Victory!");
            yield return new WaitForSecondsRealtime(0.4f);
            var conf = _run.Result.GetComponentInChildren<Confetti>();
            Assert.That(conf.GetComponent<RectMask2D>(), Is.Not.Null, "bits are clipped to the field");
            var cc = new Vector3[4]; ((RectTransform)conf.transform).GetWorldCorners(cc);
            var hc = new Vector3[4]; ((RectTransform)_screen.Hud.transform).GetWorldCorners(hc);
            Assert.That(cc[1].y, Is.LessThanOrEqualTo(hc[0].y + 0.01f), "confetti starts under the HUD");
        }

        // ---- C3: monkeys called by the king, purple slime splitting.
        [UnityTest]
        public IEnumerator PurpleSplit_Pops()
        {
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy('P', 0.45f, 1);
            Flow.Battle.DebugSetHp(slot, 1);
            Assert.That(StepUntilSpawn('p'), Is.True);
            Assert.That(_run.Battle.LastSpawnFx, Is.EqualTo("split"));
            Assert.That(_run.Battle.Particles.ActiveCount, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator KingCallsMonkeys_SmokeAndAlert()
        {
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy('K', 0.4f, 1);
            Flow.Battle.DebugSetHp(slot, (int)(Flow.Battle.Enemy(slot).MaxHp * 0.61f));
            Assert.That(StepUntilSpawn('m'), Is.True);
            Assert.That(_run.Battle.LastSpawnFx, Is.EqualTo("summon"));
            Assert.That(_run.Battle.GetComponentsInChildren<Text>().Any(t => t.text == "!"), Is.True, "the king shouts");
        }

        // ---- A4 (review): the King's fall plays out in slow motion for 0.4 s; Reduce Motion skips it.
        bool StepUntilKill(char code, int maxTicks = 4000)
        {
            for (int i = 0; i < maxTicks && Flow.Phase == RunPhase.Battle; i++)
            {
                _run.StepTicks(1);
                for (int k = 0; k < Flow.Battle.EventCount; k++)
                {
                    ref readonly var e = ref Flow.Battle.Event(k);
                    if (e.Type == CombatEventType.Kill && e.Code == code) return true;
                }
            }
            return false;
        }

        [UnityTest]
        public IEnumerator BossKill_SlowsTheBattle_Briefly()
        {
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0f, 0); // the battle goes on after the King
            int king = Flow.Battle.DebugPlaceEnemy('K', 0.45f, 1);
            Flow.Battle.DebugSetHp(king, 1);
            Assert.That(StepUntilKill('K'), Is.True);
            Assert.That(_run.SlowMoRemaining, Is.GreaterThan(0.3f));
            _run.Paused = false;
            yield return new WaitForSecondsRealtime(0.1f); // past the 40 ms hit-stop
            float t0 = Flow.Battle.Time, r0 = Time.unscaledTime;
            yield return new WaitForSecondsRealtime(0.2f);
            float simRate = (Flow.Battle.Time - t0) / (Time.unscaledTime - r0);
            Assert.That(simRate, Is.LessThan(0.6f * _run.Speed), "slow motion");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_run.SlowMoRemaining, Is.EqualTo(0f));

            Juice.ReduceMotion = true;
            _run.Paused = true;
            int second = Flow.Battle.DebugPlaceEnemy('K', 0.45f, 1);
            Flow.Battle.DebugSetHp(second, 1);
            Assert.That(StepUntilKill('K'), Is.True);
            Assert.That(_run.SlowMoRemaining, Is.EqualTo(0f), "Reduce Motion: no slow-mo");
        }

        // ---- D3: drums join the battle music while the boss is on the field.
        [UnityTest]
        public IEnumerator BossEntry_AddsDrums_UntilBattleEnds()
        {
            yield return StartPaused();
            Assert.That(AudioPlayer.BossDrums, Is.False);
            Flow.Battle.DebugPlaceEnemy('K', 0.1f, 1);
            _run.StepTicks(1);
            Assert.That(AudioPlayer.BossDrums, Is.True);
            AudioPlayer.PlayMusic(false);
            Assert.That(AudioPlayer.BossDrums, Is.False, "the prepare loop has no drums");
        }

        // ---- E1: a bought toy flies from its card into the stash.
        [UnityTest]
        public IEnumerator Buy_FliesFromCardToStash()
        {
            Flow.Run.Coins = 50;
            var before = Flow.Run.Stash.Items.Select(i => i.Uid).ToList();
            var card = (RectTransform)_run.Shop.CardButton(0).transform;
            var cardAt = WorldCenter(card);
            _run.Shop.CardButton(0).onClick.Invoke();
            _screen.Detail.BuyButton.onClick.Invoke();
            yield return null;
            var bought = Flow.Run.Stash.Items.First(i => !before.Contains(i.Uid));
            var view = _screen.ViewOf(bought.Uid);
            float early = Vector3.Distance(WorldCenter(view.Rect), cardAt);
            yield return new WaitForSecondsRealtime(0.6f);
            float late = Vector3.Distance(WorldCenter(view.Rect), cardAt);
            Assert.That(early, Is.LessThan(late * 0.6f), "it starts at the card and travels to its stash slot");
        }

        // ---- E2: a merge says the new level.
        [UnityTest]
        public IEnumerator Merge_ShowsLevelUp()
        {
            var extra = _screen.Service.AddToStash(Flow.Balance.Item("tennis-ball"));
            yield return new WaitForSecondsRealtime(0.4f);
            int target = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid;
            Assert.That(_screen.Service.Merge(extra.Uid, target).Ok, Is.True);
            yield return null;
            Assert.That(_screen.LevelUpText.gameObject.activeInHierarchy, Is.True);
            Assert.That(_screen.LevelUpText.text, Is.EqualTo("Lv 2!"));
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(_screen.LevelUpText.gameObject.activeSelf, Is.False);
        }

        // ---- E3: dragging a support over the bag lights the attack items it would buff.
        [UnityTest]
        public IEnumerator DraggingSupport_PreviewsBuffTargets()
        {
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var uid in Flow.Run.Stash.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            var tennis = _screen.Service.AddToStash(Flow.Balance.Item("tennis-ball"));
            Assert.That(_screen.Service.Drop(tennis.Uid, DropTarget.Bag(new Cell(1, 1))).Ok, Is.True);
            var biscuit = _screen.Service.AddToStash(Flow.Balance.Item("bone-biscuit"));
            yield return new WaitForSecondsRealtime(0.4f);
            var drag = _screen.GetComponent<DragController>();
            var canvas = _screen.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.worldCamera;
            var cellRt = (RectTransform)_screen.Backpack.transform.Find("Cell21");
            var cell = (Vector2)RectTransformUtility.WorldToScreenPoint(cam, cellRt.TransformPoint(cellRt.rect.center));
            var finger = cell - new Vector2(0f, DragController.LiftCells * _screen.Backpack.Cell * canvas.scaleFactor);
            var from = _screen.ViewOf(biscuit.Uid).FirstTile;
            drag.Begin(biscuit.Uid, 0, RectTransformUtility.WorldToScreenPoint(cam, from.TransformPoint(from.rect.center)));
            drag.Move(0, finger);
            yield return null;
            Assert.That(_screen.Backpack.HighlightOf(new Cell(1, 1)), Is.EqualTo((Color?)ItemPalette.Buff), "the tennis ball it would buff");
            Assert.That(_screen.Backpack.HighlightOf(new Cell(2, 1)), Is.EqualTo((Color?)ItemPalette.Valid), "its own spot");
            drag.End(0, finger);
        }

        // ---- E4: BATTLE breathes when the bag can fight.
        [UnityTest]
        public IEnumerator BattleButton_BreathesWhenReady()
        {
            Assert.That(_run.BattleButton.interactable, Is.True);
            float lo = 1f, hi = 0f;
            for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                lo = Mathf.Min(lo, _run.BattleGlow.color.a);
                hi = Mathf.Max(hi, _run.BattleGlow.color.a);
                yield return null;
            }
            Assert.That(hi - lo, Is.GreaterThan(0.1f));
            Juice.ReduceMotion = true;
            yield return null;
            float a = _run.BattleGlow.color.a;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(_run.BattleGlow.color.a, Is.EqualTo(a).Within(1e-4f), "Reduce Motion: steady");
        }

        // ---- E5: reroll flips the three cards one after another.
        [UnityTest]
        public IEnumerator Reroll_FlipsCardsInTurn()
        {
            Flow.Run.Coins = 50;
            _run.Shop.RerollButton.onClick.Invoke();
            float[] lowestAt = { -1f, -1f, -1f };
            float[] lowest = { 1f, 1f, 1f };
            for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < 3; i++)
                {
                    float s = _run.Shop.CardButton(i).transform.localScale.x;
                    if (s < lowest[i]) { lowest[i] = s; lowestAt[i] = t; }
                }
                yield return null;
            }
            for (int i = 0; i < 3; i++)
            {
                Assert.That(lowest[i], Is.LessThan(0.5f), $"card {i} flips");
                Assert.That(_run.Shop.CardButton(i).transform.localScale.x, Is.EqualTo(1f).Within(1e-4f));
            }
            Assert.That(lowestAt[2], Is.GreaterThan(lowestAt[0]), "in turn, left to right");
        }
    }
}
