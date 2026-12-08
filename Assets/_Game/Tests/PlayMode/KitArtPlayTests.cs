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
    public class KitArtPlayTests
    {
        RunScreen _run;
        PrepareScreen _screen;
        Bootstrap _boot;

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

        ItemView ViewOf(string id) => _screen.ViewOf(_screen.Run.Bag.Items.Concat(_screen.Run.Stash.Items).First(i => i.Def.Id == id).Uid);

        [UnityTest]
        public IEnumerator KitItem_ShowsRankArt_NoLabel()
        {
            var tennis = ViewOf("tennis-ball");
            Assert.That(tennis.IconSprite, Is.SameAs(KitArt.Item("tennis-ball", 1)));
            Assert.That(tennis.LabelShown, Is.False, "the art says what it is");
            var extra = _screen.Service.AddToStash(_screen.Run.Balance.Item("tennis-ball"));
            yield return null;
            Assert.That(_screen.Service.Merge(extra.Uid, tennis.Uid).Ok, Is.True);
            yield return null;
            Assert.That(_screen.ViewOf(tennis.Uid).IconSprite, Is.SameAs(KitArt.Item("tennis-ball", 2)), "rank 2 art after merge");
        }

        [UnityTest]
        public IEnumerator FallbackItem_KeepsProceduralIconAndLabel()
        {
            var kibble = _screen.Service.AddToStash(_screen.Run.Balance.Item("kibble-bag"));
            yield return null;
            var view = _screen.ViewOf(kibble.Uid);
            Assert.That(view.IconSprite, Is.SameAs(ProceduralArt.Item("kibble-bag")));
            Assert.That(view.LabelShown, Is.True);
        }

        [UnityTest]
        public IEnumerator Doggo_ThrowFramesFollowTheSim()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            var sim = _boot.Flow.Battle;
            var c = sim.Combat;
            for (int i = 0; i < 600 && !(sim.MotionActive && sim.MotionTime >= c.ThrowRelease); i++) _run.StepTicks(1);
            Assert.That(sim.MotionActive, Is.True, "a throw started");
            _run.Battle.Sync(sim);
            Assert.That(_run.Battle.DoggoSprite, Is.SameAs(KitArt.DoggoThrow(KitArt.ThrowFrame(sim.MotionTime, c.ThrowRelease, c.ThrowMotion))));
            Assert.That(KitArt.ThrowFrame(sim.MotionTime, c.ThrowRelease, c.ThrowMotion), Is.GreaterThanOrEqualTo(KitArt.ThrowReleaseFrame));
        }

        [UnityTest]
        public IEnumerator ReduceMotion_IdleStill()
        {
            Juice.ReduceMotion = true;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            var a = _run.Battle.DoggoSprite;
            yield return new WaitForSecondsRealtime(0.2f);
            _run.Battle.Sync(_boot.Flow.Battle);
            if (!_boot.Flow.Battle.MotionActive) Assert.That(_run.Battle.DoggoSprite, Is.SameAs(KitArt.DoggoIdle(0)));
            Assert.That(a, Is.Not.Null);
        }
    }
}
