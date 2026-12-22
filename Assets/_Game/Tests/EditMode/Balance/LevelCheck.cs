using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// M55: a quick, large-sample check of the tuning: CHECK_RUNS (default 300) random-player runs per level on seeds the
    /// tuning never saw (CHECK_SEEDS shifts them), win rate against <see cref="LevelTargets"/>. About 15 minutes.
    /// Writes docs/superpowers/evidence/m55-level-check-{CHECK_NAME}.md.
    /// </summary>
    [Explicit("about 15 minutes")]
    public class LevelCheck
    {
        [Test, Timeout(5400000)]
        public void RandomWinRates()
        {
            int runs = int.TryParse(Environment.GetEnvironmentVariable("CHECK_RUNS"), out var n) ? n : 300;
            uint seeds = uint.TryParse(Environment.GetEnvironmentVariable("CHECK_SEEDS"), out var s) ? s : 3100000u;
            string name = Environment.GetEnvironmentVariable("CHECK_NAME") ?? "check";
            var gd = GdV1.Build();
            var md = new StringBuilder();
            md.AppendLine($"# M55 level check `{name}`: {runs} random-player runs per level (seeds from {seeds})");
            md.AppendLine();
            md.AppendLine("| Level | HP scale | Thắng | Mục tiêu | Lệch | Sai số ±(95%) |");
            md.AppendLine("|---|---|---|---|---|---|");
            int hits = 0;
            for (int l = 1; l <= Levels.Count; l++) Levels.WaveCodes(l); // fill the shared cache before the threads read it
            var rates = new float[Levels.Count + 1];
            Parallel.For(1, Levels.Count + 1, new ParallelOptions { MaxDegreeOfParallelism = LevelSawtoothTuner.Threads },
                level => rates[level] = LevelSawtoothTuner.RandomRate(gd, level, Levels.HpScale(level), runs, seeds + (uint)level * 10000));
            for (int level = 1; level <= Levels.Count; level++)
            {
                float rate = rates[level];
                float target = LevelTargets.RandomWin[level - 1], err = 1.96f * (float)Math.Sqrt(rate * (1 - rate) / runs);
                bool hit = Math.Abs(rate - target) <= LevelTargets.Tolerance;
                if (hit) hits++;
                md.AppendLine($"| {level} {Levels.Name(level)} | {Levels.HpScale(level):0.00} | **{rate * 100:0}%** | {target * 100:0}% | {(rate - target) * 100:+0;-0}{(hit ? "" : " ⚠")} | {err * 100:0} |");
            }
            md.AppendLine();
            md.AppendLine($"**Trúng mục tiêu (±{LevelTargets.Tolerance * 100:0} điểm): {hits}/{Levels.Count}.**");
            File.WriteAllText($"docs/superpowers/evidence/m55-level-check-{name}.md", md.ToString());
            Assert.Pass(md.ToString());
        }
    }
}
