using System.IO;
using System.Text;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>M41 aid: how many bats live long enough to dash (buyer bot, levels 3–5). Explicit.</summary>
    [Explicit("tuning aid")]
    public class BatDashSweep
    {
        [Test]
        public void Measure()
        {
            var md = new StringBuilder("level | bats | wound up | % \n");
            for (int level = 3; level <= 5; level++)
            {
                var b = Levels.Build(GdV1.Build(), level);
                int bats = 0, dashes = 0;
                for (uint s = 1; s <= 24; s++)
                {
                    var f = new RunFlow(b, s);
                    var seen = new System.Collections.Generic.HashSet<int>();
                    var dashed = new System.Collections.Generic.HashSet<int>();
                    while (f.Phase == RunPhase.Prepare)
                    {
                        BuyerBot.Prepare(f);
                        f.StartBattle();
                        for (int i = 0; i < 60 * 180 && f.Phase == RunPhase.Battle; i++)
                        {
                            f.Tick();
                            for (int k = 0; k < f.Battle.EnemyCapacity; k++)
                            {
                                var e = f.Battle.Enemy(k);
                                if (!e.Alive || e.Def.Code != 'A') continue;
                                seen.Add(e.Id + f.Wave * 100000);
                                if (e.Dash != DashPhase.None) dashed.Add(e.Id + f.Wave * 100000);
                            }
                        }
                    }
                    bats += seen.Count; dashes += dashed.Count;
                }
                md.AppendLine($"{level} | {bats} | {dashes} | {(bats == 0 ? 0 : dashes * 100 / bats)}%");
            }
            File.WriteAllText("TestResults/bat-dash-sweep.md", md.ToString());
        }
    }
}
