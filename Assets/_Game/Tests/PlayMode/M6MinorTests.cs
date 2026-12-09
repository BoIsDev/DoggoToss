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
    /// <summary>M6 final-review minors (ledger "deferred"): pause/settings/result layering, IMMUNE, end-of-battle state.</summary>
    public class M6MinorTests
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

        void BagOnly(params (string id, int x, int y)[] items)
        {
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var uid in Flow.Run.Stash.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var (id, x, y) in items)
            {
                var item = _screen.Service.AddToStash(Flow.Balance.Item(id));
                Assert.That(_screen.Service.Drop(item.Uid, DropTarget.Bag(new Cell(x, y))).Ok, Is.True, id);
            }
        }

        IEnumerator StartPaused()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
        }

        int ImmuneCount() => _run.Battle.GetComponentsInChildren<Text>().Count(t => t.text == "IMMUNE");

        bool HitLanded(int enemyId)
        {
            for (int k = 0; k < Flow.Battle.EventCount; k++)
            {
                ref readonly var e = ref Flow.Battle.Event(k);
                if (e.Type == CombatEventType.Hit && e.EnemyId == enemyId) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator CooldownBars_ExistBeforeTheFirstBattleFrame()
        {
            _run.BattleButton.onClick.Invoke(); // no tick, no frame yet
            var tennis = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            Assert.That(_screen.ViewOf(tennis.Uid).CooldownVisible, Is.True, "bars are prewarmed when the battle starts");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PausedBattle_ShowsSettings_AnyCloseResumes_PrepareKeepsClose()
        {
            yield return StartPaused();
            Assert.That(_run.Settings.gameObject.activeSelf && _run.Settings.BattleMode, Is.True);
            _screen.Hud.SettingsButton.onClick.Invoke(); // already open: nothing doubles up
            Assert.That(_run.Settings.gameObject.activeSelf, Is.True);
            _run.Settings.CloseX.onClick.Invoke();
            yield return null;
            Assert.That(_run.Paused, Is.False, "the red X resumes too");
            Assert.That(_run.Settings.gameObject.activeSelf, Is.False);
            _run.Paused = true;
            Assert.That(_run.Settings.gameObject.activeSelf, Is.True, "any pause (focus loss too) shows Settings");
            _run.Paused = false;
            Assert.That(_run.Settings.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator PrepareSettings_HasCloseOnly()
        {
            _screen.Hud.SettingsButton.onClick.Invoke();
            yield return null;
            var s = _run.Settings;
            Assert.That(s.BattleMode, Is.False);
            Assert.That(s.CloseButton.gameObject.activeSelf, Is.True);
            Assert.That(s.ResumeButton.gameObject.activeSelf || s.RestartButton.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator SettingsOpenedDuringResultDelay_StaysOnTop()
        {
            BagOnly(("water-balloon", 0, 0));
            Flow.Run.Hp = 1;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 200 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            _screen.Hud.SettingsButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(_run.Result.gameObject.activeSelf, Is.True);
            Assert.That(_run.Settings.gameObject.activeSelf, Is.True);
            Assert.That(_run.Settings.transform.GetSiblingIndex(), Is.GreaterThan(_run.Result.transform.GetSiblingIndex()),
                "settings the player opened is not buried under the result");
        }

        [UnityTest]
        public IEnumerator Defeat_SaysWhatGotThrough_AndOffersTryAgain()
        {
            BagOnly(("water-balloon", 0, 0));
            Flow.Run.Hp = 1;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 200 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(_run.Result.Title, Does.Contain("Defeat").And.Contain("reached wave 1"));
            Assert.That(_run.Result.Title, Does.Contain("Slime got through"), "GD 2: Defeat shows the last cause");
            Assert.That(_run.Result.PlayAgainLabel, Is.EqualTo("Try again").IgnoreCase, "GD 2: Defeat → Try Again");
        }

        [UnityTest]
        public IEnumerator BattleEndingWhilePaused_ClearsPause()
        {
            BagOnly(("water-balloon", 0, 0));
            Flow.Run.Hp = 1;
            yield return StartPaused();
            for (int i = 0; i < 60 * 200 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(_run.Paused, Is.False);
        }

        [UnityTest]
        public IEnumerator ChargeLean_TiltsTheHitFlashToo()
        {
            yield return StartPaused();
            var sim = Flow.Battle;
            int boar = sim.DebugPlaceEnemy('O', 0.315f, 0);
            for (int i = 0; i < 120 && !sim.Enemy(boar).Charging; i++) _run.StepTicks(1);
            Assert.That(sim.Enemy(boar).Charging, Is.True);
            var v = _run.Battle.ViewOfEnemy(sim.Enemy(boar).Id);
            Assert.That(v.BodyLean, Is.Not.EqualTo(0f).Within(1e-3f));
            Assert.That(v.FlashLean, Is.EqualTo(v.BodyLean).Within(1e-3f), "the white flash covers the leaning body");
        }

        [UnityTest]
        public IEnumerator TennisOnIceCube_SaysNothing()
        {
            BagOnly(("tennis-ball", 0, 0));
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy('I', 0.55f, 1);
            int id = Flow.Battle.Enemy(slot).Id;
            bool hit = false;
            for (int i = 0; i < 2400 && !hit; i++) { _run.StepTicks(1); hit = HitLanded(id); }
            Assert.That(hit, Is.True);
            Assert.That(ImmuneCount(), Is.Zero, "damage is not control: no IMMUNE");
        }

        [UnityTest]
        public IEnumerator WaterOnBlueSlime_SaysNothing()
        {
            BagOnly(("water-balloon", 0, 0));
            yield return StartPaused();
            int slot = Flow.Battle.DebugPlaceEnemy('B', 0.55f, 1);
            int id = Flow.Battle.Enemy(slot).Id;
            bool hit = false;
            for (int i = 0; i < 2400 && !hit; i++) { _run.StepTicks(1); hit = HitLanded(id); }
            Assert.That(hit, Is.True);
            Assert.That(ImmuneCount(), Is.Zero, "a slime is slowed, not immune");
        }

        [UnityTest]
        public IEnumerator OneSplashOnManyIceCubes_SaysImmuneOnce()
        {
            BagOnly(("water-balloon", 0, 0));
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('I', 0.55f, 1);
            Flow.Battle.DebugPlaceEnemy('I', 0.56f, 1);
            Flow.Battle.DebugPlaceEnemy('I', 0.57f, 1);
            int n = 0;
            for (int i = 0; i < 2400 && n == 0; i++) { _run.StepTicks(1); n = ImmuneCount(); }
            Assert.That(n, Is.EqualTo(1), "one IMMUNE per splash, so damage numbers stay readable");
        }

        [UnityTest]
        public IEnumerator ProjectileInFlight_OnTheFinalTick_IsCleared()
        {
            yield return StartPaused();
            var sim = Flow.Battle;
            sim.DebugPlaceEnemy('B', 0.6f, 1);
            for (int i = 0; i < 1200 && _run.Battle.ActiveProjectileCount == 0; i++) _run.StepTicks(1);
            Assert.That(_run.Battle.ActiveProjectileCount, Is.GreaterThan(0));
            Flow.Run.Hp = 1;
            sim.DebugPlaceEnemy('B', 0.999f, 2); // leaks next tick, the toy is still in the air
            for (int i = 0; i < 60 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(_run.Battle.ActiveProjectileCount, Is.Zero, "nothing hangs frozen in the air behind the result");
        }
    }
}
