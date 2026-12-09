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
    /// <summary>M7c: damage / speed / crit / anti-air of the bag, with icons, right above the backpack.</summary>
    public class BagStatsBarTests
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

        void AssertMatchesBag()
        {
            var s = BagStats.Of(Flow.Run.Bag, Flow.Balance);
            var bar = _run.StatsBar;
            Assert.That(bar.DamageText, Is.EqualTo(BagStatsBar.FormatDamage(s.Damage)));
            Assert.That(bar.SpeedText, Is.EqualTo(BagStatsBar.FormatSpeed(s.ThrowsPerSecond)));
            Assert.That(bar.CritText, Is.EqualTo(BagStatsBar.FormatCrit(s.Crit)));
            Assert.That(bar.AirText, Is.EqualTo(s.AntiAir.ToString()));
        }

        [UnityTest]
        public IEnumerator Bar_ShowsTheBagPower_WithIcons_AboveTheBackpack()
        {
            yield return null;
            var bar = _run.StatsBar;
            Assert.That(bar.gameObject.activeInHierarchy, Is.True);
            AssertMatchesBag();
            var icons = bar.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Icon")).ToArray();
            Assert.That(icons.Length, Is.EqualTo(4));
            Assert.That(icons.All(i => i.sprite != null), Is.True);
            var bag = World(_screen.Backpack.Rect);
            Assert.That(World((RectTransform)bar.transform).yMin, Is.GreaterThanOrEqualTo(bag.yMax - 0.01f), "above the bag");
        }

        [UnityTest]
        public IEnumerator Bar_FollowsBagChanges_AndStaysInBattle()
        {
            yield return null;
            string before = _run.StatsBar.AirText;
            var frisbee = _screen.Service.AddToStash(Flow.Balance.Item("frisbee"));
            Assert.That(_screen.Service.Drop(frisbee.Uid, DropTarget.Bag(new Cell(2, 2))).Ok, Is.True);
            yield return null;
            AssertMatchesBag();
            Assert.That(_run.StatsBar.AirText, Is.Not.EqualTo(before));
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_run.StatsBar.gameObject.activeInHierarchy, Is.True, "the bag's power shows in battle too");
            var bag = World(_screen.Backpack.Rect);
            Assert.That(World((RectTransform)_run.StatsBar.transform).yMin, Is.GreaterThanOrEqualTo(bag.yMax - 0.01f));
        }

        [UnityTest]
        public IEnumerator ViewBag_PlayAgainClearsTheStatsRow()
        {
            Flow.Run.Hp = 1;
            _run.BattleButton.onClick.Invoke();
            Flow.Battle.DebugPlaceEnemy('C', 0.98f, 0); // leaks at once: Defeat
            for (int i = 0; i < 60 * 200 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            yield return new WaitForSecondsRealtime(0.9f);
            _run.Result.ViewBag.onClick.Invoke();
            yield return null;
            Assert.That(World((RectTransform)_run.Result.PlayAgain.transform).Overlaps(World((RectTransform)_run.StatsBar.transform)), Is.False);
        }

        [UnityTest]
        public IEnumerator ItemDetail_SitsRightOnTheStatsRow()
        {
            yield return null;
            var tennis = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            _screen.Detail.Show(tennis.Uid);
            yield return null;
            var detail = World((RectTransform)_screen.Detail.transform);
            var stats = World((RectTransform)_run.StatsBar.transform);
            float unit = stats.height / LayoutMath.StatsHeight; // world units per canvas unit
            Assert.That(detail.yMin - stats.yMax, Is.InRange(-0.01f, (LayoutMath.Gap + 1f) * unit), "no empty strip between the detail and the stats row");
        }
    }
}
