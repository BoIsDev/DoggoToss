using System.Collections;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    public class BattleJuiceTests
    {
        RunScreen _run;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Juice.ReduceMotion = false;
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => Juice.ReduceMotion = false;

        [UnityTest]
        public IEnumerator HitStop_PausesBriefly_NoStack()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.1f);
            _run.RequestHitStop(0.2f);
            _run.RequestHitStop(0.2f);
            Assert.That(_run.HitStopRemaining, Is.LessThanOrEqualTo(0.2f + 1e-3f), "requests never stack");
            float t = _boot.Flow.Battle.Time;
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(_boot.Flow.Battle.Time, Is.EqualTo(t), "sim frozen during hit-stop");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(_boot.Flow.Battle.Time, Is.GreaterThan(t), "sim resumes");
        }

        [UnityTest]
        public IEnumerator ReduceMotion_NoShakeNoHitStop()
        {
            Juice.ReduceMotion = true;
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.RequestHitStop(0.2f);
            Assert.That(_run.HitStopRemaining, Is.EqualTo(0f));
            _run.Battle.Shake(0.2f);
            yield return null;
            Assert.That(_run.Battle.ShakeOffset, Is.EqualTo(Vector2.zero));
        }

        [UnityTest]
        public IEnumerator Shake_MovesThenSettles()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Battle.Shake(0.15f);
            yield return null;
            Assert.That(_run.Battle.ShakeOffset, Is.Not.EqualTo(Vector2.zero));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(_run.Battle.ShakeOffset, Is.EqualTo(Vector2.zero));
        }

        [UnityTest]
        public IEnumerator ParticlePool_Overflow_Recycles()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            for (int i = 0; i < 200; i++) _run.Battle.Particles.Burst(new Vector2(100, 100), Color.red, 8);
            yield return null;
            Assert.That(_run.Battle.Particles.ActiveCount, Is.LessThanOrEqualTo(_run.Battle.Particles.Capacity));
        }
    }
}
