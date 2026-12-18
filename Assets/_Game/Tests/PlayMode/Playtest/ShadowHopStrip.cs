using System.Collections;
using System.Linq;
using DoggoToss.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace DoggoToss.Tests.PlayMode.Playtest
{
    /// <summary>M51 (user): a blue slime on the ground and at the top of its hop, to see its shadow shrink. Explicit.</summary>
    [Explicit("evidence capture")]
    public class ShadowHopStrip
    {
        [UnityTest]
        public IEnumerator CaptureShadowHop()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m51-shadow-hop");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.3f);
            run.Paused = true;
            run.Settings.gameObject.SetActive(false); // paused for the camera, without the pause screen over it
            var sim = boot.Flow.Battle;
            foreach (var code in new[] { 'B', 'R' }) // user: the red slime's shadow must act like the blue one's
            {
                for (int s = 0; s < sim.EnemyCapacity; s++) if (sim.Enemy(s).Alive) sim.DebugKill(s);
                int slot = sim.DebugPlaceEnemy(code, 0.35f, 1);
                sim.DebugSetHp(slot, 100000);
                int id = sim.Enemy(slot).Id;
                bool ground = false;
                int hops = 0, lastHop = -99;
                for (int i = 0; i < 900 && !(ground && hops >= 4); i++)
                {
                    run.StepTicks(1);
                    yield return null;
                    var v = run.Battle.ViewOfEnemy(id);
                    if (v == null) break;
                    if (!ground && i > 20 && !v.Spawning && v.BodyLift < 0.5f) { ground = true; bot.Screenshot(code + "-1-on-the-ground"); }
                    else if (v.ShadowShrink < 0.7f && i - lastHop > 30) { lastHop = i; hops++; bot.Screenshot(code + "-2-top-of-the-hop-" + hops); } // a few hops: a toy may cover one
                }
            }
            bot.SaveLog();
        }
    }
}
