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
    /// <summary>M6: what the player sees matches GD 4.2 / 7 / 9 (sim rules were already tested).</summary>
    public class M6FidelityTests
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

        void Place(string id, int x, int y)
        {
            var item = _screen.Service.AddToStash(Flow.Balance.Item(id));
            Assert.That(_screen.Service.Drop(item.Uid, DropTarget.Bag(new Cell(x, y))).Ok, Is.True, id);
        }

        void BagOnly(params (string id, int x, int y)[] items)
        {
            foreach (var uid in Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var uid in Flow.Run.Stash.Items.Select(i => i.Uid).ToList()) Flow.Inventory.Sell(uid);
            foreach (var (id, x, y) in items) Place(id, x, y);
        }

        IEnumerator StartPaused()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
        }

        bool TextShown(string s) => _run.Battle.GetComponentsInChildren<Text>().Any(t => t.text == s);

        [UnityTest]
        public IEnumerator WaterLanding_ShowsSplashRing()
        {
            BagOnly(("water-balloon", 0, 0));
            yield return StartPaused();
            for (int i = 0; i < 1800 && _run.Battle.Rings.ActiveCount == 0; i++) _run.StepTicks(1);
            Assert.That(_run.Battle.Rings.ActiveCount, Is.GreaterThan(0), "GD 4.2: Water bursts in a 0.18 radius");
            Assert.That(_run.Battle.Rings.LastItemId, Is.EqualTo("water-balloon"));
        }

        [UnityTest]
        public IEnumerator CooldownBars_FollowTheSim_OnlyInBattle()
        {
            var tennis = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            Assert.That(_screen.ViewOf(tennis.Uid).CooldownVisible, Is.False, "no bars while preparing");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.6f, 1); // cooldowns only run while something is in range (sim rule)
            _run.StepTicks(10);
            yield return null;
            var view = _screen.ViewOf(tennis.Uid);
            Assert.That(view.CooldownVisible, Is.True);
            float a = view.CooldownFill;
            for (int i = 0; i < 400 && Mathf.Approximately(view.CooldownFill, a); i++) { _run.StepTicks(1); yield return null; }
            Assert.That(view.CooldownFill, Is.Not.EqualTo(a).Within(1e-4f), "the bar moves with the item's cooldown");
            Assert.That(view.CooldownFill, Is.InRange(0f, 1f));
        }

        [UnityTest]
        public IEnumerator Cooldown_GreysTheToy_ThenLightsItFromTheTop()
        {
            // M49 (user): no bar; a thrown toy goes under a see-through black shade that clears from the top down.
            var tennis = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('B', 0.6f, 1);
            var view = _screen.ViewOf(tennis.Uid);
            for (int i = 0; i < 600 && view.CooldownShade < 0.5f; i++) { _run.StepTicks(1); yield return null; }
            float shade = view.CooldownShade;
            Assert.That(shade, Is.GreaterThan(0.5f), "just thrown: most of the toy is shaded");
            var cd = view.transform.Find("Icon/Cooldown").GetComponent<UnityEngine.UI.Image>();
            Assert.That(cd.type, Is.EqualTo(UnityEngine.UI.Image.Type.Filled));
            Assert.That(cd.fillOrigin, Is.EqualTo((int)UnityEngine.UI.Image.OriginVertical.Bottom), "light comes back from the top");
            Assert.That(cd.material.shader.name, Is.EqualTo("DoggoToss/UI/Cooldown"));
            Assert.That(view.transform.Find("Cooldown/Fill"), Is.Null, "no bar under the toy");
            for (int i = 0; i < 20; i++) { _run.StepTicks(1); yield return null; }
            Assert.That(view.CooldownShade, Is.LessThan(shade), "the shade clears as it reloads");
        }

        [UnityTest]
        public IEnumerator ControlOnIceCube_ShowsImmune()
        {
            BagOnly(("water-balloon", 0, 0));
            yield return StartPaused();
            Flow.Battle.DebugPlaceEnemy('I', 0.55f, 1);
            bool seen = false;
            for (int i = 0; i < 2400 && !seen; i++) { _run.StepTicks(1); seen = TextShown("IMMUNE"); }
            Assert.That(seen, Is.True, "GD 7.1: Ice Cube is immune to slow — say so");
        }

        [UnityTest]
        public IEnumerator BoarCharge_And_RedSlimeEnrage_AreVisible()
        {
            yield return StartPaused();
            var sim = Flow.Battle;
            int boar = sim.DebugPlaceEnemy('O', 0.315f, 0);
            int red = sim.DebugPlaceEnemy('R', 0.2f, 2);
            sim.DebugSetHp(red, 1);
            for (int i = 0; i < 120 && !sim.Enemy(boar).Charging; i++) _run.StepTicks(1);
            Assert.That(sim.Enemy(boar).Charging, Is.True);
            _run.Battle.Sync(sim);
            Assert.That(_run.Battle.ViewOfEnemy(sim.Enemy(boar).Id).ShowsCharge, Is.True, "GD 7.1: boar charge is readable");
            Assert.That(_run.Battle.ViewOfEnemy(sim.Enemy(red).Id).ShowsEnrage, Is.True, "GD 7.1: red slime below half HP speeds up");
        }

        [UnityTest]
        public IEnumerator Projectiles_UseTheThrownItemsRankArt()
        {
            var tennis = Flow.Run.Bag.Items.First(i => i.Def.Id == "tennis-ball");
            var extra = _screen.Service.AddToStash(Flow.Balance.Item("tennis-ball"));
            Assert.That(_screen.Service.Merge(extra.Uid, tennis.Uid).Ok, Is.True);
            yield return StartPaused();
            var want = KitArt.Item("tennis-ball", 2);
            bool seen = false;
            for (int i = 0; i < 1200 && !seen; i++)
            {
                _run.StepTicks(1);
                seen = _run.Battle.GetComponentsInChildren<Image>().Any(img => img.name.StartsWith("P") && img.sprite == want);
            }
            Assert.That(seen, Is.True, "a level-2 tennis ball flies as level-2 art");
        }

        [UnityTest]
        public IEnumerator Pause_IsTheSettingsPopup_ResumeContinues_RestartIsImmediate()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _screen.Hud.PauseButton.onClick.Invoke();
            yield return null;
            var s = _run.Settings;
            Assert.That(_run.Paused, Is.True);
            Assert.That(s.gameObject.activeSelf, Is.True, "pause opens Settings");
            Assert.That(s.BattleMode, Is.True);
            Assert.That(s.ResumeButton.gameObject.activeSelf && s.RestartButton.gameObject.activeSelf, Is.True);
            Assert.That(s.CloseButton.gameObject.activeSelf, Is.False, "RESUME replaces CLOSE in battle");
            s.ResumeButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Paused, Is.False);
            Assert.That(s.gameObject.activeSelf, Is.False);
            _screen.Hud.PauseButton.onClick.Invoke();
            s.RestartButton.onClick.Invoke(); // one tap: the run starts over (user's call, no confirm)
            yield return null;
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
            Assert.That(_boot.Flow.Wave, Is.EqualTo(1));
            Assert.That(s.gameObject.activeSelf, Is.False);
            Assert.That(_run.Paused, Is.False);
        }

        [UnityTest]
        public IEnumerator Result_AppearsAfterDust_ViewBag()
        {
            BagOnly(("water-balloon", 0, 0));
            Flow.Run.Hp = 1;
            _run.BattleButton.onClick.Invoke();
            for (int i = 0; i < 60 * 200 && Flow.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(_run.Result.gameObject.activeSelf, Is.False, "GD 9.1: the death dust finishes first");
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(_run.Result.gameObject.activeSelf, Is.True);
            _run.Result.ViewBag.onClick.Invoke();
            yield return null;
            Assert.That(_run.Result.BoxShown, Is.False, "GD 9.2: results offer a look at the bag");
            Assert.That(_run.Result.PlayAgain.gameObject.activeInHierarchy, Is.True, "Play again stays reachable");
            _run.Result.PlayAgain.onClick.Invoke();
            yield return null;
            Assert.That(_boot.Flow.Phase, Is.EqualTo(RunPhase.Prepare));
        }

        [UnityTest]
        public IEnumerator FinalBlow_LeavesNoStaleActor()
        {
            BagOnly(("water-balloon", 0, 0));
            Flow.Run.Hp = 1;
            _run.BattleButton.onClick.Invoke();
            int last = -1;
            for (int i = 0; i < 60 * 200 && Flow.Phase == RunPhase.Battle; i++)
            {
                _run.StepTicks(1);
                for (int k = 0; k < Flow.Battle.EventCount; k++)
                    if (Flow.Battle.Event(k).Type == CombatEventType.Leak) last = Flow.Battle.Event(k).EnemyId;
            }
            yield return null;
            Assert.That(Flow.Phase, Is.EqualTo(RunPhase.Defeat));
            Assert.That(last, Is.GreaterThanOrEqualTo(0));
            var v = _run.Battle.ViewOfEnemy(last);
            Assert.That(v == null || !v.gameObject.activeSelf, Is.True, "the enemy that ended the battle must not stay standing behind the result");
        }

        [UnityTest]
        public IEnumerator SupportSelected_HighlightsBuffedNeighbours()
        {
            Place("bone-biscuit", 2, 1); // under Tennis at (2,0): Tennis gets the buff
            yield return null;
            var biscuit = Flow.Run.Bag.Items.First(i => i.Def.Id == "bone-biscuit");
            _screen.GetComponent<DragController>().Tap(biscuit.Uid);
            yield return null;
            Assert.That(_screen.Backpack.HighlightOf(new Cell(2, 0)), Is.EqualTo((Color?)ItemPalette.Buff), "GD 9.1: show who gets the buff");
            Assert.That(_screen.Backpack.HighlightOf(new Cell(3, 3)), Is.Null);
            _screen.GetComponent<DragController>().Tap(biscuit.Uid); // close
            yield return null;
            Assert.That(_screen.Backpack.HighlightOf(new Cell(2, 0)), Is.Null);
        }
    }
}
