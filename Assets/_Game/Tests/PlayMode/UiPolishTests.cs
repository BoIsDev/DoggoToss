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
    /// <summary>Playtest screenshot review (2026-12-09): layering and edge spacing.</summary>
    public class UiPolishTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;
        RunFlow Flow => _boot.Flow;
        const float Eps = 0.5f;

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

        static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        /// <summary>World units per canvas unit (the canvas may be scaled).</summary>
        float Scale => _screen.Stage.lossyScale.x;

        [UnityTest]
        public IEnumerator PanelNames_DrawAboveTheItems_AndFollowTheirPanels()
        {
            yield return null;
            Assert.That(_screen.LabelLayer.GetSiblingIndex(), Is.GreaterThan(_screen.ItemLayer.GetSiblingIndex()),
                "BACKPACK is not covered by a top-row item or a merge pop");
            foreach (var p in new[] { _screen.Backpack.Plaque, _screen.StashRow.Plaque, _screen.Supplies.Plaque })
            {
                Assert.That(p.Visual.parent, Is.EqualTo(_screen.LabelLayer));
                var spot = WorldRect((RectTransform)p.transform);
                var shown = WorldRect(p.Visual);
                Assert.That(Vector2.Distance(spot.center, shown.center), Is.LessThan(Eps * Scale + 1e-3f), p.Label.text);
                Assert.That(Mathf.Abs(spot.width - shown.width), Is.LessThan(Eps * Scale + 1e-3f), p.Label.text);
            }
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_screen.Supplies.Plaque.Visual.gameObject.activeInHierarchy, Is.False, "hidden with its panel in battle");
            Assert.That(_screen.StashRow.Plaque.Visual.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator ItemDetail_TextClearsTheFrameAndTheClose_AndSkillsAreWords()
        {
            yield return null;
            _screen.Detail.ShowShopCard(Flow.Shop, 2); // Frisbee: has skill stats
            yield return null;
            var panel = WorldRect((RectTransform)_screen.Detail.transform);
            var text = WorldRect(_screen.Detail.BodyRect);
            var close = WorldRect((RectTransform)_screen.Detail.CloseButton.transform);
            float frame = ItemDetailPanel.Frame * Scale;
            Assert.That(text.xMin - panel.xMin, Is.GreaterThanOrEqualTo(frame), "text off the left rim");
            Assert.That(panel.yMax - text.yMax, Is.GreaterThanOrEqualTo(frame), "text off the top rim");
            Assert.That(panel.xMax - close.xMax, Is.GreaterThanOrEqualTo(frame), "✕ inside the right rim");
            Assert.That(panel.yMax - close.yMax, Is.GreaterThanOrEqualTo(frame), "✕ inside the top rim");
            Assert.That(text.xMax, Is.LessThanOrEqualTo(close.xMin + 1e-3f), "text never runs under the ✕");
            foreach (var key in new[] { StatKeys.MaxTargets, StatKeys.MaxBounces, StatKeys.CritChance, StatKeys.HealPerKill,
                         StatKeys.SlowDuration, StatKeys.RootDuration, StatKeys.PushDistance, StatKeys.Weaken })
                Assert.That(_screen.Detail.Body, Does.Not.Contain(key), "no raw data keys");
        }

        [UnityTest]
        public IEnumerator Reroll_WordStaysOffTheRightEdge()
        {
            yield return null;
            var button = WorldRect((RectTransform)_run.Shop.RerollButton.transform);
            var title = WorldRect(_run.Shop.RerollTitle);
            Assert.That(button.xMax - title.xMax, Is.GreaterThanOrEqualTo(ShopView.RerollRim * Scale - 1e-3f));
            Assert.That(_run.Shop.RerollTitleWidth, Is.LessThanOrEqualTo(_run.Shop.RerollTitle.rect.width + Eps), "REROLL fits its box");
        }

        [UnityTest]
        public IEnumerator PriceChips_StandClearOfTheSuppliesRim()
        {
            yield return null;
            var supplies = WorldRect(_screen.Supplies.Rect);
            for (int i = 0; i < 3; i++)
            {
                var chip = WorldRect(_run.Shop.PriceChip(i));
                Assert.That(chip.yMin - supplies.yMin, Is.GreaterThanOrEqualTo(LayoutMath.SuppliesFrame * Scale - 1e-3f), $"chip {i}");
            }
        }

        [UnityTest]
        public IEnumerator InBattle_ItemNamesSitAboveTheCooldownBar()
        {
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var uid in Flow.Run.Stash.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            var kibble = _screen.Service.AddToStash(Flow.Balance.Item("kibble-bag")); // placeholder art: name shown
            Assert.That(_screen.Service.Drop(kibble.Uid, DropTarget.Bag(new Cell(0, 0))).Ok, Is.True);
            yield return null;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            var v = _screen.ViewOf(kibble.Uid);
            Assert.That(v.LabelShown, Is.True);
            Assert.That(v.CooldownVisible, Is.True);
            Assert.That(v.LabelBottom, Is.LessThanOrEqualTo(v.CooldownTop + Eps), "the bar does not cut the name");
        }

        [UnityTest]
        public IEnumerator DamageNumbers_FromNeighbours_DoNotCoverEachOther()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            var at = new Vector2(500f, 500f);
            // Ids 1 and 6 share a column: before, "CRIT 224" sat on "8".
            pool.ShowHit(1, 224, true, at);
            pool.ShowHit(6, 8, false, at);
            pool.ShowHit(11, 31, false, at);
            yield return null;
            var live = Enumerable.Range(0, FloatingTextPool.HitSlotCount).Where(pool.IsLive).Select(pool.Box).ToList();
            Assert.That(live.Count, Is.EqualTo(3));
            for (int a = 0; a < live.Count; a++)
                for (int b = a + 1; b < live.Count; b++)
                    Assert.That(live[a].Overlaps(live[b]), Is.False, $"{live[a]} vs {live[b]}");
        }
    }
}
