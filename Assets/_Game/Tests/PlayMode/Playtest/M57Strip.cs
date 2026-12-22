using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode.Playtest
{
    /// <summary>M57: frames of the tossed kills, combo, HP trail, swinging piece, and the "AD +N" button. Explicit.</summary>
    [Explicit("evidence capture")]
    public class M57Strip
    {
        [UnityTest]
        public IEnumerator Capture()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            Juice.ReduceMotion = false;
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m57-feel");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var screen = Object.FindFirstObjectByType<PrepareScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            var drag = screen.GetComponent<DragController>();
            run.WavePanel.CloseTap();
            var extra = screen.Service.AddToStash(screen.Run.Balance.Item("tennis-ball"));
            yield return new WaitForSecondsRealtime(1f);

            var p = bot.ScreenOf(screen.ViewOf(extra.Uid).FirstTile);
            drag.Begin(extra.Uid, 0, p);
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                p += new Vector2(900f, 500f) * Time.unscaledDeltaTime;
                drag.Move(0, p);
                yield return null;
            }
            bot.Note($"lean {drag.Lean:0.0}");
            bot.Screenshot("drag-swing-and-hint");
            drag.Cancel();
            yield return new WaitForSecondsRealtime(0.4f);

            boot.Flow.Run.Coins = 0;
            screen.Refresh();
            run.Shop.Refresh();
            yield return null;
            bot.Screenshot("shop-ad-coins");

            boot.Flow.Run.Hp = 100000;
            run.BattleButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            run.enabled = false; // this capture steps the battle itself (Paused would cover the field with Settings)
            var sim = boot.Flow.Battle;
            for (int i = 0; i < 9; i++) sim.DebugPlaceEnemy("BMC"[i % 3], 0.25f + 0.05f * i, i % 3);
            int shots = 0;
            for (int n = 0; n < 4000 && shots < 10 && boot.Flow.Phase == RunPhase.Battle; n++)
            {
                for (int s = 0; s < sim.EnemyCapacity; s++) if (sim.Enemy(s).Alive && shots > 1) sim.DebugSetHp(s, 1);
                run.StepTicks(1);
                bool shoot = false;
                for (int k = 0; k < sim.EventCount; k++)
                    shoot |= sim.Event(k).Type == CombatEventType.Kill || shots < 2 && sim.Event(k).Type == CombatEventType.Hit;
                if (!shoot) continue;
                yield return new WaitForSecondsRealtime(0.08f);
                bot.Screenshot($"battle-{shots++}-{run.Battle.ComboText.Replace("!", "")}");
            }
            bot.SaveLog();
        }
    }
}
