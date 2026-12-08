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

        sealed class Allocator : MonoBehaviour
        {
            public static object Sink;
            void Update() => Sink = new byte[32];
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
        public IEnumerator Battle_ZeroGcPerFrame()
        {
            // A busy late-game bag: pierce, pellets, arcs, area, armour-pierce.
            Place("frisbee", 2, 1);
            Place("kibble-bag", 0, 2);
            Place("fish-toy", 2, 3);
            Place("water-balloon", 3, 0);
            Place("mud-ball", 1, 1);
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
            for (int i = 0; i < 150; i++) { _run.StepTicks(4); yield return null; }
            var updates = FrameUpdates();
            Assert.That(updates.Count, Is.GreaterThan(5), "game Update()s found");
            int frames = 0, dirty = 0;
            var dirtyEvents = new System.Text.StringBuilder();
            for (int i = 0; i < 150 && _boot.Flow.Phase == RunPhase.Battle; i++)
            {
                bool clean = true;
                try
                {
                    Assert.That(() =>
                    {
                        _run.StepTicks(4);
                        for (int u = 0; u < updates.Count; u++) updates[u]();
                    }, Is.Not.AllocatingGCMemory());
                }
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
