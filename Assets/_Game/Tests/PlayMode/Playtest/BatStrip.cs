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
    /// <summary>M39: a level-3 bat — flight frames, then its dash, shot by shot. Explicit.</summary>
    [Explicit("evidence capture")]
    public class BatStrip
    {
        [UnityTest]
        public IEnumerator CaptureBat()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            var bot = new UiBot(1080, 1920, "docs/superpowers/evidence/m39");
            yield return null;
            yield return null;
            var run = Object.FindFirstObjectByType<RunScreen>();
            var boot = Object.FindFirstObjectByType<Bootstrap>();
            boot.Settings.Unlock(3);
            boot.PlayLevel(3);
            yield return null;
            KitPopupTests.PickKit();
            var f = boot.Flow;
            f.Run.Hp = 100000;
            while (!f.CurrentWave.SpawnCodes.Contains('A'))
            {
                f.StartBattle();
                for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++) run.StepTicks(1);
                run.FinishClearHold();
            }
            run.WavePanel.CloseTap();
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (var uid in f.Run.Bag.Items.Select(i => i.Uid).ToList()) f.Inventory.Sell(uid);
            f.Inventory.MoveToBag(f.Run.Stash.Items.First().Uid, new Cell(0, 0));
            run.BattleButton.onClick.Invoke();
            int bat = -1, shots = 0;
            DashPhase last = DashPhase.None;
            int sinceShot = 99;
            for (int i = 0; i < 60 * 120 && f.Phase == RunPhase.Battle && shots < 14; i++)
            {
                run.StepTicks(1);
                yield return null;
                var sim = f.Battle;
                if (bat < 0)
                    for (int s = 0; s < sim.EnemyCapacity; s++)
                        if (sim.Enemy(s).Alive && sim.Enemy(s).Def.Code == 'A' && sim.Enemy(s).P > 0.62f) { bat = sim.Enemy(s).Id; break; }
                if (bat < 0) continue;
                int slot = -1;
                for (int s = 0; s < sim.EnemyCapacity; s++) if (sim.Enemy(s).Alive && sim.Enemy(s).Id == bat) slot = s;
                if (slot < 0) { bot.Screenshot("hit"); break; }
                var e = sim.Enemy(slot);
                sinceShot++;
                bool phaseChange = e.Dash != last;
                int every = e.Dash == DashPhase.None ? 6 : e.Dash == DashPhase.Windup ? 9 : 2;
                if (phaseChange || sinceShot >= every)
                {
                    bot.Screenshot($"{e.Dash.ToString().ToLowerInvariant()}-p{e.P:0.00}");
                    shots++;
                    sinceShot = 0;
                    last = e.Dash;
                }
            }
            bot.SaveLog();
        }
    }
}
