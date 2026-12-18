using System.Collections;
using System.Collections.Generic;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>M39 (user): the bat flies frame by frame; from level 3 it winds up ("!"), dashes and brakes on its frames.</summary>
    public class BatViewTests
    {
        RunScreen _run;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        /// <summary>Plays level <paramref name="level"/> until its first bat leaves; the frames each bat view showed, in order.</summary>
        IEnumerator Watch(int level, List<int> seen)
        {
            _boot.Settings.Unlock(level);
            _boot.PlayLevel(level);
            yield return null;
            KitPopupTests.PickKit(); // M44: levels 2–5 start from a kit
            var f = _boot.Flow;
            f.Run.Hp = 100000;
            while (f.Phase == RunPhase.Prepare && !System.Array.Exists(f.CurrentWave.SpawnCodes.ToCharArray(), c => c == 'A'))
            {
                f.StartBattle();
                for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++) _run.StepTicks(1);
                _run.FinishClearHold();
            }
            Assert.That(f.Phase, Is.EqualTo(RunPhase.Prepare));
            foreach (var uid in new List<int>(System.Linq.Enumerable.Select(f.Run.Bag.Items, i => i.Uid))) f.Inventory.Sell(uid); // let them fly
            f.Inventory.MoveToBag(f.Run.Stash.Get(0)?.Uid ?? 0, new Cell(0, 0));
            if (!f.CanStartBattle) Assert.Inconclusive("no attack item to start with");
            _run.BattleButton.onClick.Invoke();
            int bat = -1;
            for (int i = 0; i < 60 * 120 && f.Phase == RunPhase.Battle; i++)
            {
                _run.StepTicks(1);
                foreach (var v in _run.Battle.GetComponentsInChildren<EnemyView>())
                {
                    if (v.BatFrame < 0) continue;
                    if (bat < 0) bat = v.EnemyId;
                    if (v.EnemyId == bat && (seen.Count == 0 || seen[seen.Count - 1] != v.BatFrame)) seen.Add(v.BatFrame);
                }
            }
            Assert.That(bat, Is.GreaterThanOrEqualTo(0), "a bat flew");
        }

        [UnityTest]
        public IEnumerator Level3_Bat_Flies_WindsUp_ThenDashesIntoDoggo_OnItsFrames()
        {
            var seen = new List<int>();
            yield return Watch(3, seen);
            // M41 (user): 12 flight frames, a 3-frame wind-up, a launch, then the dash loop all the way into Doggo.
            Assert.That(seen.FindAll(x => x < KitArt.BatFlyFrames).Count, Is.GreaterThan(KitArt.BatFlyFrames), "flaps through the flight frames");
            int w = seen.IndexOf(KitArt.BatWindup), l = seen.IndexOf(KitArt.BatLaunch), d = seen.IndexOf(KitArt.BatDash);
            Assert.That(w, Is.GreaterThan(0), "wind-up after some flight");
            Assert.That(seen.IndexOf(KitArt.BatWindup + 2), Is.GreaterThan(w), "the wind-up coils through its frames");
            Assert.That(l, Is.GreaterThan(w), "then it bursts out");
            Assert.That(d, Is.GreaterThan(l), "then the dash loop");
            for (int k = 1; k < KitArt.BatDashFrames; k++) Assert.That(seen.Contains(KitArt.BatDash + k), Is.True, "every dash frame");
            Assert.That(seen[seen.Count - 1], Is.GreaterThanOrEqualTo(KitArt.BatLaunch), "it never goes back to flying: it dashes into Doggo");
            Assert.That(_run.Battle.BatWindups, Is.GreaterThan(0), "the wind-up shows its \"!\"");
        }

        [UnityTest]
        public IEnumerator Level2_Bat_OnlyFlies()
        {
            var seen = new List<int>();
            yield return Watch(2, seen); // M53: bats first come on level 2
            Assert.That(seen.TrueForAll(x => x < KitArt.BatFlyFrames), Is.True, "no dash before level 3");
            Assert.That(seen.Count, Is.GreaterThan(5));
        }

        // M39 review: hits on a flyer land on its drawn body (it flies FlyLift above its ground spot), not on its shadow.
        [Test]
        public void HitsOnAFlyer_LandOnItsBody()
        {
            var b = _boot.Flow.Balance;
            var pos = new Vec2(0.5f, 0.5f);
            var ground = _run.Battle.EventSpot(pos, 'B', b);
            var flyer = _run.Battle.EventSpot(pos, 'A', b);
            Assert.That(b.Enemy('A').Flying, Is.True);
            Assert.That(flyer.x, Is.EqualTo(ground.x));
            Assert.That(ground.y - flyer.y, Is.EqualTo(BattleView.FlyLift * _run.Battle.FieldHeight).Within(0.01f));
            Assert.That(_run.Battle.EventSpot(pos, '\0', b), Is.EqualTo(ground), "events without an enemy stay on the ground");
        }
    }
}
