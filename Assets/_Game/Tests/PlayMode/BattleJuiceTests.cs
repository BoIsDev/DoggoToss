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
            SettingsTests.ResetPrefs(tutorialDone: true); // never inherit the developer's saved settings
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => Juice.ReduceMotion = false;

        /// <summary>M47 (user): battles run at 2x by default; the dev button cycles 2x, 4x, 1x and back.</summary>
        [UnityTest]
        public IEnumerator Battle_StartsAt2x()
        {
            Assert.That(_run.Speed, Is.EqualTo(2f), "default");
            _run.BattleButton.onClick.Invoke();
            yield return null;
            Assert.That(_run.Speed, Is.EqualTo(2f), "battle starts at 2x");
            var hud = Object.FindFirstObjectByType<HudView>();
            Assert.That(hud.transform.Find("Speed").GetComponentInChildren<UnityEngine.UI.Text>().text, Is.EqualTo("2x"));
            hud.SpeedClicked();
            Assert.That(_run.Speed, Is.EqualTo(4f));
            hud.SpeedClicked();
            Assert.That(_run.Speed, Is.EqualTo(1f));
            hud.SpeedClicked();
            Assert.That(_run.Speed, Is.EqualTo(2f));
        }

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
    
        [UnityTest]
        public IEnumerator HitStop_ConservesTicks()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.1f);
            float sim0 = _boot.Flow.Battle.Time, real0 = Time.realtimeSinceStartup;
            _run.RequestHitStop(0.2f);
            yield return new WaitForSecondsRealtime(0.6f);
            float simAdvance = _boot.Flow.Battle.Time - sim0;
            float expected = (Time.realtimeSinceStartup - real0 - 0.2f) * _run.Speed;
            Assert.That(simAdvance, Is.EqualTo(expected).Within(0.1f), "no ticks lost or fast-forwarded after the pause");
        }

        [UnityTest]
        public IEnumerator HitStop_Cooldown_SpacesBackToBackRequests()
        {
            _run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.1f);
            _run.RequestHitStop(0.04f);
            yield return new WaitForSecondsRealtime(0.1f);
            _run.RequestHitStop(0.04f);
            Assert.That(_run.HitStopRemaining, Is.EqualTo(0f), "a crit right after a hit-stop does not freeze again");
            yield return new WaitForSecondsRealtime(0.6f);
            _run.RequestHitStop(0.04f);
            Assert.That(_run.HitStopRemaining, Is.GreaterThan(0f));
        }
    
        [UnityTest]
        public IEnumerator HitNumbers_ReadableAndNotStacked()
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            var pool = _run.Battle.GetComponentInChildren<FloatingTextPool>();
            var at = new Vector2(500f, 500f);
            pool.ShowHit(1, 75, false, at);
            pool.ShowHit(2, 26, false, at);
            yield return null;
            var shown = new System.Collections.Generic.List<UnityEngine.UI.Text>();
            foreach (var t in pool.GetComponentsInChildren<UnityEngine.UI.Text>()) if (t.text == "75" || t.text == "26") shown.Add(t);
            Assert.That(shown.Count, Is.EqualTo(2));
            Assert.That(Mathf.Abs(shown[0].rectTransform.anchoredPosition.x - shown[1].rectTransform.anchoredPosition.x),
                Is.GreaterThanOrEqualTo(24f), "two enemies hit at the same spot don't merge into one number (\"7526\")");
            foreach (var t in shown)
            {
                Assert.That(t.GetComponent<UnityEngine.UI.Outline>(), Is.Not.Null, "light outline over the sky (demo)");
                Assert.That(t.fontStyle, Is.EqualTo(FontStyle.Bold));
            }
        }
    }
}
