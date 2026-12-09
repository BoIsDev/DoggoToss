using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DoggoToss.Core;
using DoggoToss.Tests.Balance;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>
    /// M8 auto-balance. For each level, searches the HP scale at which the reasonable BuyerBot wins close to the target
    /// curve T(L) = W1 × (1 − 0.65·(L−1)/19), W1 = its win rate on the GD run. Writes LevelTable.cs and a report.
    /// Explicit: run it after changing waves, items or the bot (tools/run-tests.sh DoggoToss.Tests.LevelLadder.LevelTuner).
    /// </summary>
    [Explicit]
    public class LevelTuner
    {
        const int Seeds = 32;
        /// <summary>HP scales measured per level (each with its own seeds), fitted by <see cref="Fit"/>.</summary>
        static readonly float[] Grid = { 0.7f, 0.85f, 1f, 1.15f, 1.3f, 1.5f };
        public const string TablePath = "Assets/_Game/Scripts/Core/Levels/LevelTable.cs";
        public const string ReportPath = "docs/superpowers/evidence/m8-level-balance.md";

        public static float WinRate(BalanceDef gd, int level, float scale, int seeds, uint firstSeed, bool buy = true)
        {
            var b = Levels.Build(gd, level, scale);
            int wins = 0;
            for (int s = 0; s < seeds; s++) if (BuyerBot.PlayRun(b, firstSeed + (uint)s, buy).won) wins++;
            return (float)wins / seeds;
        }

        static double _slope;
        static string _w1Raw;

        public static float Target(float w1, int level) => w1 * (1f - 0.65f * (level - 1) / (Levels.Count - 1));

        static double Logit(double p) => Math.Log(p / (1 - p));
        static double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));

        /// <summary>
        /// Fits logit P(win) = a[level] + b·ln(scale) to (wins, runs) at each grid scale: one shared slope from every
        /// level's runs, one intercept per level (~190 runs each). Alternating 1-D Newton steps; the problem is convex.
        /// </summary>
        public static (double[] a, double b) Fit(int[,] wins, int runs)
        {
            int levels = wins.GetLength(0);
            var a = new double[levels];
            double b = -1.0;
            for (int iter = 0; iter < 200; iter++)
            {
                for (int l = 0; l < levels; l++)
                {
                    double g = 0, h = 0;
                    for (int k = 0; k < Grid.Length; k++)
                    {
                        double p = Sigmoid(a[l] + b * Math.Log(Grid[k]));
                        g += wins[l, k] - runs * p;
                        h += runs * p * (1 - p);
                    }
                    a[l] += g / Math.Max(h, 1e-6);
                }
                double gb = 0, hb = 0;
                for (int l = 0; l < levels; l++)
                    for (int k = 0; k < Grid.Length; k++)
                    {
                        double x = Math.Log(Grid[k]), p = Sigmoid(a[l] + b * x);
                        gb += x * (wins[l, k] - runs * p);
                        hb += x * x * runs * p * (1 - p);
                    }
                b += gb / Math.Max(hb, 1e-6);
            }
            return (a, b);
        }

        [Test]
        public void TuneAllLevels_WriteTable()
        {
            var gd = GdV1.Build();
            var scale = new float[Levels.Count];
            var rate = new float[Levels.Count];
            var wins = new int[Levels.Count, Grid.Length];
            for (int level = 1; level <= Levels.Count; level++)
                for (int k = 0; k < Grid.Length; k++)
                    wins[level - 1, k] = (int)Math.Round(WinRate(gd, level, Grid[k], Seeds, 1 + (uint)(k * Seeds)) * Seeds); // fresh seeds per scale: independent samples
            var (a, b) = Fit(wins, Seeds);
            float w1 = (float)Sigmoid(a[0]); // the GD run's modelled win rate (scale 1)
            scale[0] = 1f;
            rate[0] = w1;
            var log = new StringBuilder();
            for (int level = 2; level <= Levels.Count; level++)
            {
                float target = Math.Max(Target(w1, level), 0.06f); // always winnable
                // a + b·ln(s) = logit(target)  →  s = exp((logit(target) − a) / b), kept in a sane band.
                double s = b < -0.05 ? Math.Exp((Logit(target) - a[level - 1]) / b) : 1.0;
                scale[level - 1] = (float)Math.Round(Math.Max(0.6, Math.Min(2.0, s)), 2);
                rate[level - 1] = (float)Sigmoid(a[level - 1] + b * Math.Log(scale[level - 1]));
                string raw = string.Join(" ", Enumerable.Range(0, Grid.Length).Select(k => wins[level - 1, k]));
                log.AppendLine($"| {level} | {Levels.Theme(level)} | {LevelWaves.Generate(gd, level).Sum(w => w.SpawnCodes.Length)} | {target:P0} | {scale[level - 1]:0.00} | {rate[level - 1]:P0} | {raw} |");
            }
            Console.WriteLine($"slope b = {b:0.00}");
            _slope = b;
            _w1Raw = string.Join(" ", Enumerable.Range(0, Grid.Length).Select(k => wins[0, k]));

            string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture) + "f";
            var cs = new StringBuilder();
            cs.AppendLine("namespace DoggoToss.Core");
            cs.AppendLine("{");
            cs.AppendLine("    /// <summary>");
            cs.AppendLine("    /// M8 auto-balance output (regenerate with the Explicit EditMode test LevelTuner): per-level HP scale and the");
            cs.AppendLine($"    /// BuyerBot win rate it produced over {Seeds} seeds. Level 1 is the GD run (scale 1).");
            cs.AppendLine("    /// </summary>");
            cs.AppendLine("    public static class LevelTable");
            cs.AppendLine("    {");
            cs.AppendLine("        public static readonly float[] HpScale =");
            cs.AppendLine("        {");
            cs.AppendLine("            " + string.Join(", ", scale.Select(F)) + ",");
            cs.AppendLine("        };");
            cs.AppendLine();
            cs.AppendLine("        public static readonly float[] BotWinRate =");
            cs.AppendLine("        {");
            cs.AppendLine("            " + string.Join(", ", rate.Select(F)) + ",");
            cs.AppendLine("        };");
            cs.AppendLine("    }");
            cs.AppendLine("}");
            File.WriteAllText(TablePath, cs.ToString());

            var md = new StringBuilder();
            md.AppendLine("# M8 — Level balance (auto-tuned)");
            md.AppendLine();
            md.AppendLine($"Generated by `LevelTuner` (EditMode, Explicit). Bot: `BuyerBot` (reasonable buyer), {Seeds} seeds per point.");
            md.AppendLine($"Target win rate T(L) = W1 × (1 − 0.65·(L−1)/19), W1 = {w1:P0} (level 1 = the GD run, untouched).");
            md.AppendLine();
            md.AppendLine($"Model: logit P(win) = a[level] + b·ln(HP scale), fitted to all runs; shared slope b = {_slope:0.00}. \"Bot wins\" is the modelled rate at the chosen scale; raw = wins out of {Seeds} at each grid scale.");
            md.AppendLine();
            md.AppendLine("| Level | Theme | Enemies (5 waves) | Target | HP scale | Bot wins | Raw wins per grid scale |");
            md.AppendLine("|---|---|---|---|---|---|---|");
            md.AppendLine($"| 1 | Classic | {gd.Waves.Sum(w => w.SpawnCodes.Length)} | — | 1.00 | {w1:P0} | {_w1Raw} |");
            md.Append(log);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, md.ToString());
            Assert.Pass(md.ToString());
        }
    }
}
