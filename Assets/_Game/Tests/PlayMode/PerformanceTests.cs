using System.Linq;
using System.Collections;
using System;
using System.Collections.Generic;
using System.Reflection;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>Prompt §11: 0 B GC per frame in battle — sim and everything drawn for it.</summary>
    public class PerformanceTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;

        static class Allocator
        {
            public static object Sink;
        }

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
        public void TearDown()
        {
            SettingsTests.ClearPrefs();
        }

        void Place(string id, int x, int y)
        {
            var item = _screen.Service.AddToStash(_screen.Run.Balance.Item(id));
            Assert.That(_screen.Service.Drop(item.Uid, DropTarget.Bag(new Cell(x, y))).Ok, Is.True, id);
        }

        /// <summary>Brings the King to just above an HP threshold so the next hit calls monkeys (M7 C3 path).</summary>
        static void PrimeSummon(CombatSim sim, float fraction)
        {
            for (int s = 0; s < sim.EnemyCapacity; s++)
            {
                ref readonly var e = ref sim.Enemy(s);
                if (e.Alive && e.Def.Code == 'K') { sim.DebugSetHp(s, (int)(e.MaxHp * fraction) + 1); return; }
            }
        }

        /// <summary>
        /// Every per-frame Update() our game scripts run, as delegates built up front (building them allocates;
        /// calling them does not). The engine would call exactly these each frame.
        /// </summary>
        static List<Action> FrameUpdates()
        {
            var list = new List<Action>();
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (!mb.isActiveAndEnabled || mb.GetType().Namespace == null || !mb.GetType().Namespace.StartsWith("DoggoToss")) continue;
                var m = mb.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null);
                if (m != null) list.Add((Action)Delegate.CreateDelegate(typeof(Action), mb, m));
            }
            return list;
        }

        [UnityTest]
        public IEnumerator GcProbe_DetectsAllocation()
        {
            yield return null;
            Assert.That(() => { Allocator.Sink = new byte[32]; }, Is.AllocatingGCMemory(), "the gate sees a 32-byte allocation");
            Assert.That(() => { }, Is.Not.AllocatingGCMemory());
        }

        /// <summary>
        /// Players only: the Editor adds its own allocations around uGUI and object lookups. Run with
        /// `PLATFORM=StandaloneOSX tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests`.
        /// </summary>
        [UnityTest]
        [UnityPlatform(exclude = new[] { RuntimePlatform.OSXEditor, RuntimePlatform.WindowsEditor, RuntimePlatform.LinuxEditor })]
        public IEnumerator Battle_ZeroGcPerFrame([Values(0, 1)] int bag)
        {
            // A busy late-game bag: pierce, pellets, arcs, area, armour-pierce, push, root, trap (starter toys sold).
            foreach (var uid in _boot.Flow.Run.Bag.Items.Select(i => i.Uid).ToList()) _boot.Flow.Inventory.Sell(uid);
            // Two bags (all twelve paths don't fit 4×4): the M7 review asked for chicken/rope/banana word popups and traps.
            if (bag == 0)
            {
                Place("frisbee", 2, 1);
                Place("kibble-bag", 0, 2);
                Place("fish-toy", 2, 3);
                Place("water-balloon", 3, 0);
                Place("mud-ball", 1, 1);
                Place("rope-knot", 0, 0);
            }
            else
            {
                Place("frisbee", 0, 0);
                Place("kibble-bag", 2, 0);
                Place("banana-peel", 0, 2);
                Place("rubber-chicken", 2, 2);
                Place("water-balloon", 3, 2);
                Place("mud-ball", 3, 3);
            }
            // First use of a code path (JIT, static init) allocates once; it is not a per-frame cost. Run a headless
            // wave-5 battle with this bag first so every sim path the measured battle takes is already compiled.
            var flow = _boot.Flow;
            int hp = flow.Run.Hp, coins = flow.Run.Coins; // the warm-up sim shares the run: leaks/raccoons touch it
            var warm = new CombatSim(flow.Balance, flow.Run, flow.Balance.Waves[flow.Balance.Waves.Count - 1], 7);
            foreach (var code in "BRMCAQTOFIPK")
                for (int lane = 0; lane < 3; lane++) warm.DebugPlaceEnemy(code, 0.05f * lane, lane);
            for (int t = 0; t < 4000; t++) warm.Tick();
            flow.Run.Hp = hp;
            flow.Run.Coins = coins;
            _run.BattleButton.onClick.Invoke(); // real HP: leaks change the HUD like in a real run
            yield return null;
            _run.Paused = true; // this test drives the frames itself: 4 ticks each, like 4x at 60 FPS
            var sim = _boot.Flow.Battle;
            foreach (var code in "BRMCAQTOFIPK")
                for (int lane = 0; lane < 2; lane++) sim.DebugPlaceEnemy(code, 0.05f * lane, lane); // stays under the 64 cap
            // Warm up for 10 s of sim (150 frames at 4 ticks): every toy has thrown at least once (Water's 3 s cooldown
            // included), so one-off first-use growth — uGUI's internal lists sized by the biggest burst so far — is
            // behind us. What remains is the steady per-frame cost, which must be zero.
            for (int i = 0; i < 150; i++)
            {
                if (i == 10)
                {
                    // The rare moments happen once while warming up too: their first-ever run (JIT, uGUI growth) is
                    // a one-off; the measured window below repeats them and must then be allocation-free.
                    sim.DebugPlaceEnemy('Q', 0.99f, 0);
                    sim.DebugPlaceEnemy('C', 0.99f, 2);
                    sim.DebugPlaceEnemy('P', 0.30f, 1);
                    PrimeSummon(sim, 0.60f); // the King calls monkeys: smoke + "!" once while warming up
                    // Crits are random: show one crit popup + sound now so a first crit inside the window is not a first use.
                    _run.Battle.GetComponentInChildren<FloatingTextPool>().ShowHit(-1, 123, true, new Vector2(400f, 400f));
                    AudioPlayer.Play(Sfx.Crit);
                }
                _run.StepTicks(4);
                yield return null;
            }
            var updates = FrameUpdates();
            Assert.That(updates.Count, Is.GreaterThan(5), "game Update()s found");
            int frames = 0, dirty = 0;
            var dirtyEvents = new System.Text.StringBuilder();
            var seen = new bool[32];
            bool seenCrit = false, seenRaccoonLeak = false;
            var battle = _run.Battle;
            var hud = _screen.Hud;
            // One real frame: 4 ticks (4x at 60 FPS) with their events, view sync, HUD, every game Update and the uGUI
            // rebuild (mesh/text/layout run in willRenderCanvases — forced here so they are measured too).
            TestDelegate frame = () =>
            {
                for (int k = 0; k < 4 && flow.Phase == RunPhase.Battle; k++)
                {
                    flow.Tick();
                    battle.Consume(sim);
                    for (int e = 0; e < sim.EventCount; e++)
                    {
                        ref readonly var ev = ref sim.Event(e);
                        seen[(int)ev.Type] = true;
                        if (ev.Type == CombatEventType.Hit && ev.Crit) seenCrit = true;
                        if (ev.Type == CombatEventType.Leak && ev.Code == 'Q') seenRaccoonLeak = true;
                    }
                }
                if (flow.Phase == RunPhase.Battle) battle.Sync(sim);
                hud.Render(flow.Run);
                for (int u = 0; u < updates.Count; u++) updates[u]();
                Canvas.ForceUpdateCanvases();
            };
            for (int i = 0; i < 150 && flow.Phase == RunPhase.Battle; i++)
            {
                if (i == 20)
                {
                    // Make the rare, expensive moments happen inside the measured window: leaks (HUD + popup),
                    // a raccoon leak (penalty popup) and a purple slime that splits when it dies.
                    sim.DebugPlaceEnemy('Q', 0.99f, 0);
                    sim.DebugPlaceEnemy('C', 0.99f, 2);
                    sim.DebugPlaceEnemy('P', 0.30f, 1);
                    PrimeSummon(sim, 0.30f); // ...and again inside the window
                }
                bool clean = true;
                try { Assert.That(frame, Is.Not.AllocatingGCMemory()); }
                catch (AssertionException) { clean = false; }
                if (!clean)
                {
                    dirty++;
                    for (int e = 0; e < sim.EventCount; e++) dirtyEvents.Append(sim.Event(e).Type).Append(' ');
                    dirtyEvents.Append("| ");
                }
                frames++;
                yield return null;
            }
            foreach (var t in new[] { CombatEventType.Throw, CombatEventType.Hit, CombatEventType.Kill, CombatEventType.Leak, CombatEventType.Spawn })
                Assert.That(seen[(int)t], Is.True, $"{t} happened in the measured frames");
            // Crits are random (~10%): not required here; they use the same size-40 popup path as leaks.
            Assert.That(seenRaccoonLeak, Is.True, "a raccoon leak happened in the measured frames");
            Assert.That(frames, Is.GreaterThanOrEqualTo(120), "enough battle frames measured (no early defeat/clear)");
            Assert.That(sim.Overflowed, Is.False, "test stays within the sim's pools");
            Assert.That(dirty, Is.EqualTo(0), $"{dirty} of {frames} battle frames allocated; last-tick events: {dirtyEvents}");
        }
    
        [UnityTest]
        public IEnumerator Bootstrap_Targets60Fps()
        {
            yield return null;
            Assert.That(Application.targetFrameRate, Is.EqualTo(60), "prompt §11");
        }
    }
}
