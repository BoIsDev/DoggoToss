using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// M55: picks the HP scale of every level so the random player (PlaytestStats "random") wins
    /// <see cref="LevelTargets.RandomWin"/>. Bisects on a log scale; writes LevelTable.cs. Run by hand (about 30 minutes):
    ///   tools/run-tests.sh DoggoToss.Tests.Balance.LevelSawtoothTuner      (TUNE_LEVELS="2,5,9" tunes only those)
    /// </summary>
    [Explicit("writes LevelTable.cs (about 30 minutes)")]
    public class LevelSawtoothTuner
    {
        public const string TablePath = "Assets/_Game/Scripts/Core/Levels/LevelTable.cs";
        const int Steps = 7;
        /// <summary>Runs per bisection step: TUNE_RUNS (default 100). M60: 100 runs swing ±10 points, so a retune of a few
        /// levels uses 400 (±5).</summary>
        static int Runs => int.TryParse(Environment.GetEnvironmentVariable("TUNE_RUNS"), out var r) && r > 0 ? r : 100;
        /// <summary>Levels simulated side by side (each has its own seeds and slot, so the result is the same as one by one).</summary>
        public static int Threads => Math.Max(1, Math.Min(8, Environment.ProcessorCount / 2));
        const float Lo = 0.2f, Hi = 2.4f;

        /// <summary>The random player's win rate on <paramref name="level"/> at <paramref name="scale"/> (kits cycle).</summary>
        public static float RandomRate(BalanceDef gd, int level, float scale, int runs, uint firstSeed)
        {
            var b = Levels.Build(gd, level, scale);
            int kits = b.StartKits?.Count ?? 1, wins = 0;
            for (int i = 0; i < runs; i++)
                if (PlaytestStats.Play(b, level, "random", firstSeed + (uint)i, i % kits).Won) wins++;
            return (float)wins / runs;
        }

        [Test, Timeout(7200000)]
        public void Tune()
        {
            var gd = GdV1.Build();
            var scales = Enumerable.Range(1, Levels.Count).Select(Levels.HpScale).ToArray();
            var only = Environment.GetEnvironmentVariable("TUNE_LEVELS");
            var levels = string.IsNullOrEmpty(only) ? Enumerable.Range(1, Levels.Count).ToArray() : only.Split(',').Select(int.Parse).ToArray();
            var log = new StringBuilder();
            for (int l = 1; l <= Levels.Count; l++) Levels.WaveCodes(l); // fill the shared cache before the threads read it
            Parallel.ForEach(levels, new ParallelOptions { MaxDegreeOfParallelism = Threads }, level =>
            {
                float target = LevelTargets.RandomWin[level - 1], lo = (float)Math.Log(Lo), hi = (float)Math.Log(Hi);
                for (int s = 0; s < Steps; s++)
                {
                    float mid = (lo + hi) / 2f;
                    if (RandomRate(gd, level, (float)Math.Exp(mid), Runs, 20000) > target) lo = mid; else hi = mid; // more HP, fewer wins
                }
                scales[level - 1] = (float)Math.Round(Math.Exp((lo + hi) / 2f), 2);
                lock (log) log.AppendLine($"L{level}: {scales[level - 1]:0.00} (target {target:P0})");
                UnityEngine.Debug.Log($"SawtoothTuner L{level}: {scales[level - 1]:0.00}");
            });
            var t = new StringBuilder();
            t.AppendLine("namespace DoggoToss.Core");
            t.AppendLine("{");
            t.AppendLine("    /// <summary>");
            t.AppendLine("    /// M55: HP scales of all 20 levels. Written by LevelSawtoothTuner (tools/run-tests.sh");
            t.AppendLine("    /// DoggoToss.Tests.Balance.LevelSawtoothTuner); see docs/superpowers/evidence/m55-balance.md. Do not edit by hand.");
            t.AppendLine("    /// </summary>");
            t.AppendLine("    public static class LevelTable");
            t.AppendLine("    {");
            t.AppendLine("        public static readonly float[] HpScales = { " + string.Join(", ", scales.Select(s => s.ToString("0.00", CultureInfo.InvariantCulture) + "f")) + " };");
            t.AppendLine("    }");
            t.AppendLine("}");
            File.WriteAllText(TablePath, t.ToString());
            Assert.Pass(log.ToString());
        }
    }
}
