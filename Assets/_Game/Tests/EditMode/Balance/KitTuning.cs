using System.Collections.Generic;
using System.Linq;
using System.Text;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// M44: by-hand measurements used to pick the start kits and HP scales of levels 2–5 (EconomyReportTests checks the
    /// result). Run: tools/run-tests.sh DoggoToss.Tests.Balance.KitTuning
    /// </summary>
    public class KitTuning
    {
        static readonly BalanceDef Gd = GdV1.Build();

        /// <summary>Two bag items (the first at 0,0, the second at the first spot it fits) and one stash item.</summary>
        static StartKit Kit(string a, string b, string stash)
        {
            var run = new RunState(Gd);
            var defA = Gd.Item(a);
            run.Bag.Place(run.CreateItem(defA), new Cell(0, 0));
            var defB = Gd.Item(b);
            Cell at = default;
            for (int i = 0; i < 16; i++)
                if (run.Bag.CanPlace(defB, new Cell(i % 4, i / 4))) { at = new Cell(i % 4, i / 4); break; }
            return new StartKit($"{a}+{b}/{stash}", $"{a}+{b}/{stash}", "", new[] { (a, new Cell(0, 0)), (b, at) }, new[] { stash });
        }

        static BalanceDef With(BalanceDef b, IReadOnlyList<StartKit> kits) =>
            new BalanceDef(b.Version, b.Items, b.Enemies, b.Waves, b.Economy, b.Combat, b.Shop, kits, b.ShopRules);

        static int Rate(BalanceDef b, int kit, int seeds)
        {
            int wins = 0;
            for (uint s = 1; s <= seeds; s++) if (EconomyBot.Play(b, s, true, kit).won) wins++;
            return wins * 100 / seeds;
        }

        static readonly StartKit[] Candidates =
        {
            Kit("frisbee", "banana-peel", "tennis-ball"),
            Kit("frisbee", "rope-knot", "mud-ball"),
            Kit("frisbee", "rubber-chicken", "tennis-ball"),
            Kit("frisbee", "water-balloon", "tennis-ball"),
            Kit("kibble-bag", "banana-peel", "tennis-ball"),
            Kit("kibble-bag", "rubber-chicken", "tennis-ball"),
            Kit("kibble-bag", "water-balloon", "tennis-ball"),
            Kit("rubber-chicken", "fish-toy", "banana-peel"),
            Kit("fish-toy", "treat-jar", "mud-ball"),
            Kit("frisbee", "tennis-ball", "mud-ball"),
            Kit("bone-boomerang", "fish-toy", "tennis-ball"),
            Kit("bone-boomerang", "rubber-chicken", "tennis-ball"),
            Kit("water-balloon", "bone-boomerang", "fish-toy"),
            Kit("tennis-ball", "treat-jar", "fish-toy"),
            Kit("bone-boomerang", "treat-jar", "tennis-ball"),
            Kit("fish-toy", "treat-jar", "water-balloon"),
        };

        [Test, Explicit]
        public void CandidatesPerLevel()
        {
            const int seeds = 32;
            var sb = new StringBuilder("kit | L2 | L3 | L4 | L5\n");
            var levels = Enumerable.Range(2, 4).Select(l => With(Levels.Build(Gd, l), Candidates)).ToArray();
            for (int k = 0; k < Candidates.Length; k++)
                sb.AppendLine(Candidates[k].Id + " | " + string.Join(" | ", levels.Select(b => Rate(b, k, seeds) + "%")));
            Assert.Pass(sb.ToString());
        }

        [Test, Explicit]
        public void ScalesPerLevel()
        {
            const int seeds = 48;
            var scales = new[] { 0.5f, 0.6f, 0.7f, 0.8f };
            var sb = new StringBuilder("level kit | " + string.Join(" | ", scales.Select(s => s.ToString("0.00"))) + "\n");
            for (int level = 2; level <= Levels.HandMade; level++)
            {
                var kits = LevelKits.For(level);
                for (int k = 0; k < kits.Count; k++)
                    sb.AppendLine($"L{level} {kits[k].Id} | " + string.Join(" | ", scales.Select(s => Rate(Levels.Build(Gd, level, s), k, seeds) + "%")));
            }
            Assert.Pass(sb.ToString());
        }

        static readonly (int level, float[] scales)[] Fine =
        {
            (2, new[] { 0.6f, 0.65f }), (3, new[] { 0.85f, 0.9f }), (4, new[] { 0.88f, 0.92f }),
        };

        static readonly StartKit[] LastLevel =
        {
            Kit("bone-boomerang", "tennis-ball", "water-balloon"),
            Kit("bone-boomerang", "treat-jar", "tennis-ball"),
            Kit("bone-boomerang", "fish-toy", "tennis-ball"),
            Kit("water-balloon", "bone-boomerang", "tennis-ball"),
            Kit("rubber-chicken", "fish-toy", "water-balloon"),
            Kit("fish-toy", "treat-jar", "tennis-ball"),
            Kit("tennis-ball", "treat-jar", "fish-toy"),
            Kit("water-balloon", "fish-toy", "tennis-ball"),
            Kit("frisbee", "banana-peel", "tennis-ball"),
            Kit("frisbee", "rope-knot", "mud-ball"),
            Kit("kibble-bag", "mud-ball", "tennis-ball"),
            Kit("kibble-bag", "banana-peel", "tennis-ball"),
        };

        [Test, Explicit]
        public void FineScales()
        {
            var sb = new StringBuilder();
            foreach (var (level, scales) in Fine)
            {
                var kits = LevelKits.For(level);
                for (int k = 0; k < kits.Count; k++)
                    sb.AppendLine($"L{level} {kits[k].Id} | " + string.Join(" | ", scales.Select(s => $"{s:0.00}: {Rate(Levels.Build(Gd, level, s), k, 96)}%")));
            }
            foreach (var s in new[] { 0.5f, 0.55f })
            {
                var b = With(Levels.Build(Gd, 5, s), LastLevel);
                for (int k = 0; k < LastLevel.Length; k++) sb.AppendLine($"L5 {s:0.00} {LastLevel[k].Id} | {Rate(b, k, 48)}%");
            }
            Assert.Pass(sb.ToString());
        }
    }
}
