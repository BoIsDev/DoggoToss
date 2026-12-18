using System.Linq;
using System.Text;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// M53: BuyerBot's win rate of each hand-made level over a range of HP scales (average of the level's kits), used
    /// to pick <see cref="Levels"/>' HP scales. Run: tools/run-tests.sh DoggoToss.Tests.Balance.LadderSweep
    /// </summary>
    [Explicit("balance sweep (minutes)")]
    public class LadderSweep
    {
        const int Seeds = 48;
        static readonly float[] Scales = { 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1.0f, 1.1f, 1.25f, 1.4f };

        public static int Rate(BalanceDef b, int seeds)
        {
            int kits = b.StartKits?.Count ?? 1, wins = 0;
            for (int k = 0; k < kits; k++)
                for (uint s = 1; s <= seeds; s++)
                    if (EconomyBot.Play(b, s, true, b.StartKits == null ? -1 : k).won) wins++;
            return wins * 100 / (seeds * kits);
        }

        [Test, Timeout(3600000)]
        public void Sweep()
        {
            var gd = GdV1.Build();
            // SWEEP="1:1.4,1.6;2:0.5,0.6" picks levels and scales (default: every level over Scales).
            var plan = Enumerable.Range(1, Levels.HandMade).Select(l => (l, Scales)).ToList();
            var env = System.Environment.GetEnvironmentVariable("SWEEP");
            if (!string.IsNullOrEmpty(env))
                plan = env.Split(';').Select(part => part.Split(':')).Select(p => (int.Parse(p[0]),
                    p[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray())).ToList();
            var sb = new StringBuilder();
            foreach (var (level, scales) in plan)
                sb.AppendLine($"L{level} | " + string.Join(" | ", scales.Select(s => $"{s:0.00}: {Rate(Levels.Build(gd, level, s), Seeds)}%")));
            System.IO.File.WriteAllText("docs/superpowers/evidence/m53-hp-sweep.txt", sb.ToString());
            Assert.Pass(sb.ToString());
        }

        static StartKit Kit(BalanceDef gd, string a, string b, string stash)
        {
            var run = new RunState(gd);
            run.Bag.Place(run.CreateItem(gd.Item(a)), new Cell(0, 0));
            Cell at = default;
            for (int i = 0; i < 16; i++)
                if (run.Bag.CanPlace(gd.Item(b), new Cell(i % 4, i / 4))) { at = new Cell(i % 4, i / 4); break; }
            return new StartKit($"{a}+{b}/{stash}", $"{a}+{b}/{stash}", "", new[] { (a, new Cell(0, 0)), (b, at) }, new[] { stash });
        }

        /// <summary>M53: start-kit candidates for levels 3 and 4 at their HP scale (96 seeds each).</summary>
        [Test, Timeout(3600000)]
        public void KitCandidates()
        {
            var gd = GdV1.Build();
            var sets = new (int level, string[][] kits)[]
            {
                (3, new[] { new[] { "rubber-chicken", "fish-toy", "water-balloon" }, new[] { "rubber-chicken", "fish-toy", "tennis-ball" },
                            new[] { "bone-boomerang", "fish-toy", "tennis-ball" }, new[] { "rubber-chicken", "fish-toy", "mud-ball" },
                            new[] { "kibble-bag", "rubber-chicken", "tennis-ball" }, new[] { "bone-boomerang", "tennis-ball", "water-balloon" } }),
                (4, new[] { new[] { "water-balloon", "fish-toy", "tennis-ball" }, new[] { "bone-boomerang", "treat-jar", "tennis-ball" },
                            new[] { "bone-boomerang", "fish-toy", "tennis-ball" }, new[] { "bone-boomerang", "rubber-chicken", "tennis-ball" },
                            new[] { "water-balloon", "fish-toy", "mud-ball" }, new[] { "bone-boomerang", "treat-jar", "water-balloon" },
                            new[] { "water-balloon", "bone-boomerang", "tennis-ball" }, new[] { "bone-boomerang", "tennis-ball", "water-balloon" } }),
            };
            var sb = new StringBuilder();
            foreach (var (level, kits) in sets)
            {
                var b = Levels.Build(gd, level);
                var list = kits.Select(k => Kit(gd, k[0], k[1], k[2])).ToList();
                var with = new BalanceDef(b.Version, b.Items, b.Enemies, b.Waves, b.Economy, b.Combat, b.Shop, list, b.ShopRules);
                for (int k = 0; k < list.Count; k++)
                {
                    int wins = 0;
                    for (uint s = 1; s <= 96; s++) if (EconomyBot.Play(with, s, true, k).won) wins++;
                    sb.AppendLine($"L{level} {list[k].Id}: {wins * 100 / 96}%");
                }
            }
            System.IO.File.WriteAllText("docs/superpowers/evidence/m53-kit-candidates.txt", sb.ToString());
            Assert.Pass(sb.ToString());
        }
    }
}
