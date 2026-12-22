using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// M59: start-kit candidates for one level on many threads. KITS="L2:a+b/stash;L4:..." (default: a themed list on
    /// levels 2 and 4), KIT_SEEDS (default 64), KIT_FROM (first seed, default 1). Buyer = BuyerBot, random = the random
    /// player of PlaytestStats. Writes TestResults/kit-balance.md. Run: tools/run-tests.sh DoggoToss.Tests.Balance.KitBalance
    /// </summary>
    [Explicit("measurement")]
    public class KitBalance
    {
        static readonly BalanceDef Gd = GdV1.Build();
        static readonly string[] Pool =
        {
            "tennis-ball", "bone-boomerang", "frisbee", "fish-toy", "water-balloon", "banana-peel", "rubber-chicken",
            "kibble-bag", "mud-ball", "rope-knot", "treat-jar",
        };

        static StartKit Kit(string a, string b, string stash)
        {
            var run = new RunState(Gd);
            run.Bag.Place(run.CreateItem(Gd.Item(a)), new Cell(0, 0));
            var at = BuyerBot.FirstFit(run, Gd.Item(b));
            if (at == null) return null;
            string id = $"{a}+{b}/{stash}";
            return new StartKit(id, id, "", new[] { (a, new Cell(0, 0)), (b, at.Value) }, new[] { stash });
        }

        /// <summary>Every pair with a stash item that is worth 22–26 coins (LevelKitsTests) and is not three of a kind.</summary>
        static IEnumerable<StartKit> All()
        {
            foreach (var stash in new[] { "tennis-ball", "water-balloon", "mud-ball", "fish-toy" })
                for (int i = 0; i < Pool.Length; i++)
                    for (int j = i + 1; j < Pool.Length; j++)
                    {
                        if (Pool[i] == stash || Pool[j] == stash) continue;
                        int value = Gd.Item(Pool[i]).Price + Gd.Item(Pool[j]).Price + Gd.Item(stash).Price;
                        if (value < 22 || value > 26) continue;
                        var k = Kit(Pool[i], Pool[j], stash);
                        if (k != null) yield return k;
                    }
        }

        [Test, Timeout(3600000)]
        public void Measure()
        {
            int seeds = int.TryParse(Environment.GetEnvironmentVariable("KIT_SEEDS"), out var n) ? n : 64;
            uint from = uint.TryParse(Environment.GetEnvironmentVariable("KIT_FROM"), out var f) ? f : 1u;
            var jobs = new List<(int level, StartKit kit)>();
            var env = Environment.GetEnvironmentVariable("KITS");
            if (string.IsNullOrEmpty(env))
                foreach (int level in new[] { 2, 4 }) jobs.AddRange(All().Select(k => (level, k)));
            else
                foreach (var part in env.Split(';'))
                {
                    var p = part.Split(':', '+', '/');
                    jobs.Add((int.Parse(p[0].Substring(1)), Kit(p[1], p[2], p[3])));
                }
            for (int l = 1; l <= Levels.Count; l++) Levels.WaveCodes(l); // fill the shared cache before the threads read it
            var rows = new (float buyer, float random)[jobs.Count];
            Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = LevelSawtoothTuner.Threads }, i =>
            {
                var b0 = Levels.Build(Gd, jobs[i].level);
                var b = new BalanceDef(b0.Version, b0.Items, b0.Enemies, b0.Waves, b0.Economy, b0.Combat, b0.Shop, new[] { jobs[i].kit }, b0.ShopRules);
                int wins = 0, random = 0;
                for (uint s = 0; s < seeds; s++)
                {
                    if (EconomyBot.Play(b, from + s, true, 0).won) wins++;
                    if (!string.IsNullOrEmpty(env) && PlaytestStats.Play(b, jobs[i].level, "random", 7000000u + from + s, 0).Won) random++;
                }
                rows[i] = ((float)wins / seeds, (float)random / seeds);
            });
            var md = new StringBuilder($"{seeds} seeds from {from}\n\n| Level | Kit | Buyer | Random |\n|---|---|---|---|\n");
            foreach (int i in Enumerable.Range(0, jobs.Count).OrderBy(i => jobs[i].level).ThenBy(i => rows[i].buyer))
                md.AppendLine($"| {jobs[i].level} | {jobs[i].kit.Id} | {rows[i].buyer * 100:0}% | {rows[i].random * 100:0}% |");
            Directory.CreateDirectory("TestResults");
            File.WriteAllText("TestResults/kit-balance.md", md.ToString());
            Assert.Pass(md.ToString());
        }
    }
}
