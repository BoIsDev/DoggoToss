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
    /// <summary>M7 group A game feel: bag kick, impact stars, enemy squash, death pop, lane warning, low HP, coin flight.</summary>
    public class M7FeelTests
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

        ItemInstance BagOnly(string id)
        {
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var uid in Flow.Run.Stash.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            var item = _screen.Service.AddToStash(Flow.Balance.Item(id));
            Assert.That(_screen.Service.Drop(item.Uid, DropTarget.Bag(new Cell(0, 0))).Ok, Is.True, id);
            return item;
        }

        IEnumerator StartPaused()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f); // the dock slide is over
            _run.Paused = true;
        }

        /// <summary>Steps until an event of this type; its enemy id goes to <see cref="_lastEnemy"/>.</summary>
        bool StepUntil(CombatEventType type, int maxTicks = 3000)
        {
            for (int i = 0; i < maxTicks && Flow.Phase == RunPhase.Battle; i++)
            {
                _run.StepTicks(1);
                for (int k = 0; k < Flow.Battle.EventCount; k++)
                    if (Flow.Battle.Event(k).Type == type) { _lastEnemy = Flow.Battle.Event(k).EnemyId; return true; }
            }
            return false;
        }
        int _lastEnemy = -1;

        [UnityTest]
        public IEnumerator Throw_KicksTheBagPieceThatThrew()
        {
            var tennis = BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(StepUntil(CombatEventType.Throw), Is.True);
            var view = _screen.ViewOf(tennis.Uid);
            Assert.That(view.Kicking, Is.True, "the piece answers its own throw");
            Assert.That(view.Rect.localScale.x, Is.GreaterThan(1.05f));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(view.Kicking, Is.False);
            Assert.That(view.Rect.localScale.x, Is.EqualTo(1f).Within(1e-4f), "back to its exact size");
        }

        [UnityTest]
        public IEnumerator Hit_PopsAStar_AndSquashesTheEnemy()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            Assert.That(_run.Battle.Impacts.ActiveCount, Is.GreaterThan(0), "impact star at the hit");
            var v = _run.Battle.ViewOfEnemy(_lastEnemy); // the enemy this hit landed on
            Assert.That(v.BodySquash.x, Is.GreaterThan(1.05f), "squashed wide");
            Assert.That(v.BodyOffsetX, Is.GreaterThan(1f), "knocked back from Doggo");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(v.BodySquash.x, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(v.BodyOffsetX, Is.EqualTo(0f).Within(1e-3f));
        }

        [UnityTest]
        public IEnumerator Kill_PopsInsteadOfVanishing_ThenReturnsToThePool()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.3f, 1);
            Assert.That(StepUntil(CombatEventType.Kill), Is.True);
            _run.StepTicks(0); // sync
            Assert.That(_run.Battle.DyingCount, Is.GreaterThanOrEqualTo(1), "the fallen slime plays its pop");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_run.Battle.DyingCount, Is.Zero, "and goes back to the pool");
        }

        [UnityTest]
        public IEnumerator ReduceMotion_NoKick_NoSquash_NoPop()
        {
            Juice.ReduceMotion = true;
            var tennis = BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.3f, 1);
            Assert.That(StepUntil(CombatEventType.Hit), Is.True);
            Assert.That(_screen.ViewOf(tennis.Uid).Kicking, Is.False);
            Assert.That(_run.Battle.ViewOfEnemy(_lastEnemy).BodySquash.x, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(StepUntil(CombatEventType.Kill), Is.True);
            _run.StepTicks(0);
            Assert.That(_run.Battle.DyingCount, Is.Zero);
            Assert.That(_run.Battle.ScreenFlashing, Is.False);
        }

        [UnityTest]
        public IEnumerator LaneGlows_WhenAnEnemyIsAboutToGetThrough()
        {
            BagOnly("tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.9f, 2);
            _run.StepTicks(1);
            Assert.That(_run.Battle.LaneWarned(2), Is.True);
            Assert.That(_run.Battle.LaneWarned(0), Is.False);
            Assert.That(_run.Battle.LaneWarned(1), Is.False);
        }

        [UnityTest]
        public IEnumerator LowHp_PulsesTheBar()
        {
            yield return null;
            var hud = _screen.Hud;
            Flow.Run.Hp = 100;
            hud.Render(Flow.Run);
            Assert.That(hud.LowHp, Is.False);
            Flow.Run.Hp = 20;
            hud.Render(Flow.Run);
            Assert.That(hud.LowHp, Is.True, "20/100 is low");
            yield return new WaitForSecondsRealtime(0.08f);
            Assert.That(hud.LowHpGlowing, Is.True);
            Flow.Run.Hp = 100;
            hud.Render(Flow.Run);
            yield return null;
            Assert.That(hud.LowHpGlowing, Is.False);
        }

        [UnityTest]
        public IEnumerator RewardCoins_FlyIn_AndTheWalletCountsUp()
        {
            yield return null;
            var hud = _screen.Hud;
            Flow.Run.Coins = 30;
            hud.Render(Flow.Run);
            _run.Coins.Fly(new Vector2(500f, 400f), 14, 16, hud);
            Assert.That(hud.ShownCoins, Is.EqualTo(14), "the wallet waits for the coins");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(hud.ShownCoins, Is.InRange(14, 30));
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.That(hud.ShownCoins, Is.EqualTo(30), "every coin landed");
            Assert.That(hud.HoldingCoins, Is.False);
            Assert.That(_run.Coins.Flying, Is.False);
        }

        [UnityTest]
        public IEnumerator SpendingWhileCoinsFly_ShowsTheRealTotal()
        {
            yield return null;
            var hud = _screen.Hud;
            Flow.Run.Coins = 30;
            hud.Render(Flow.Run);
            _run.Coins.Fly(new Vector2(500f, 400f), 14, 16, hud);
            Flow.Run.Coins = 10; // bought something mid-flight
            hud.Render(Flow.Run);
            Assert.That(hud.ShownCoins, Is.LessThanOrEqualTo(10), "never shows coins the player no longer has");
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(hud.ShownCoins, Is.EqualTo(10));
        }
    }
}
