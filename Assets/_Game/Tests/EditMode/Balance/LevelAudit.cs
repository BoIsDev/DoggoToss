using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// M53 (user): what each hand-made level throws at the player and how often it is won, to design the ladder.
    /// Per level: enemy kinds (new ones, the boss), each kind's share; BuyerBot's win rate per kit and the wave it
    /// loses at; a random shopper over many seeds to try many bags, and the win rate of each toy and toy set it ended
    /// with. Run: tools/run-tests.sh DoggoToss.Tests.Balance.LevelAudit (AUDIT_NAME=before|after names the report).
    /// </summary>
    [Explicit("balance audit (minutes)")]
    public class LevelAudit
    {
        const int BuyerSeeds = 96, RandomSeeds = 240;

        static readonly Dictionary<char, string> Short = new Dictionary<char, string>
        {
            { 'B', "Blue" }, { 'R', "Red" }, { 'M', "Monkey" }, { 'C', "Chicken" }, { 'Q', "Raccoon" }, { 'A', "Bat" },
            { 'T', "Turtle" }, { 'O', "Boar" }, { 'F', "Fish" }, { 'P', "Purple" }, { 'I', "Ice" }, { 'K', "KING" },
        };

        public struct RunResult
        {
            public bool Won;
            public int Reached;
            public string[] Bag; // "id:level" of the bag when the last battle started
        }

        /// <summary>A shopper that buys a random affordable toy that fits or merges, until it rolls a stop.</summary>
        public static RunResult PlayRandom(BalanceDef b, uint seed, int kit)
        {
            var rng = new Random((int)seed * 7919 + kit);
            var flow = new RunFlow(b, seed);
            BuyerBot.ChooseKit(flow, kit);
            string[] bag = null;
            while (flow.Phase == RunPhase.Prepare)
            {
                for (int guard = 0; guard < 20; guard++)
                {
                    BuyerBot.Tidy(flow);
                    if (flow.Run.Stash.FirstEmpty() < 0 || rng.NextDouble() < 0.12) break;
                    var options = new List<int>();
                    for (int c = 0; c < flow.Shop.Cards.Count; c++)
                    {
                        var card = flow.Shop.Cards[c];
                        if (card.Sold || card.Price > flow.Run.Coins) continue;
                        bool merges = flow.Run.Bag.Items.Any(i => i.Def == card.Item && i.Level == card.Level && i.Level < ItemInstance.MaxLevel);
                        if (merges || BuyerBot.FirstFit(flow.Run, card.Item).HasValue) options.Add(c);
                    }
                    if (options.Count == 0)
                    {
                        if (flow.Run.Coins >= flow.Shop.RerollCost + 6 && rng.NextDouble() < 0.5) { flow.Shop.Reroll(); continue; }
                        break;
                    }
                    flow.Shop.Buy(options[rng.Next(options.Count)]);
                }
                BuyerBot.Tidy(flow);
                bag = flow.Run.Bag.Items.Select(i => i.Def.Id + ":" + i.Level).ToArray();
                flow.StartBattle();
                for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            }
            return new RunResult { Won = flow.Phase == RunPhase.Victory, Reached = flow.Wave, Bag = bag };
        }

        public static RunResult PlayBuyer(BalanceDef b, uint seed, int kit)
        {
            var flow = new RunFlow(b, seed);
            BuyerBot.ChooseKit(flow, kit);
            string[] bag = null;
            while (flow.Phase == RunPhase.Prepare)
            {
                BuyerBot.Prepare(flow);
                bag = flow.Run.Bag.Items.Select(i => i.Def.Id + ":" + i.Level).ToArray();
                flow.StartBattle();
                for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++) flow.Tick();
            }
            return new RunResult { Won = flow.Phase == RunPhase.Victory, Reached = flow.Wave, Bag = bag };
        }

        static string Kinds(IEnumerable<char> codes) => string.Join(", ", codes.Distinct().Select(c => Short.TryGetValue(c, out var n) ? n : c.ToString()));

        static string Names(IEnumerable<string> ids) => string.Join(" + ", ids.Select(Pretty));

        static string Pretty(string id) => id switch
        {
            "tennis-ball" => "Tennis", "bone-boomerang" => "Boomerang", "frisbee" => "Frisbee", "fish-toy" => "Fish toy",
            "water-balloon" => "Balloon", "banana-peel" => "Banana", "bone-biscuit" => "Biscuit", "rubber-chicken" => "Chicken toy",
            "kibble-bag" => "Kibble", "mud-ball" => "Mud", "rope-knot" => "Rope", "treat-jar" => "Jar", _ => id,
        };

        [Test, Timeout(3600000)]
        public void Audit()
        {
            string name = Environment.GetEnvironmentVariable("AUDIT_NAME");
            if (string.IsNullOrEmpty(name)) name = "now";
            var gd = GdV1.Build();
            var md = new StringBuilder();
            md.AppendLine($"# M53 — Level audit ({name})");
            md.AppendLine();
            md.AppendLine($"Generated by `LevelAudit` (headless). BuyerBot: {BuyerSeeds} seeds per start kit. Random shopper: {RandomSeeds} seeds per level " +
                          "(spread over the kits), to try many bags. A run is 5 waves; it is lost when Doggo's HP reaches 0.");
            md.AppendLine();
            md.AppendLine("## Summary");
            md.AppendLine();
            md.AppendLine("| Level | HP scale | Kinds | New kinds | Boss | Enemies (w1→w5) | BuyerBot wins | Random wins | Buyer lost at |");
            md.AppendLine("|---|---|---|---|---|---|---|---|---|");
            var detail = new StringBuilder();
            var seen = new HashSet<char>();
            for (int level = 1; level <= Levels.HandMade; level++)
            {
                var b = Levels.Build(gd, level);
                var waves = b.Waves.Select(w => w.SpawnCodes).ToArray();
                var all = string.Concat(waves);
                var kinds = all.Distinct().ToArray();
                var fresh = kinds.Where(c => !seen.Contains(c)).ToArray();
                foreach (var c in kinds) seen.Add(c);
                int kitCount = b.StartKits?.Count ?? 1;

                var buyer = new List<(int kit, RunResult r)>();
                for (int k = 0; k < kitCount; k++)
                    for (uint s = 1; s <= BuyerSeeds; s++) buyer.Add((k, PlayBuyer(b, s, b.StartKits == null ? -1 : k)));
                var random = new List<RunResult>();
                for (uint s = 1; s <= RandomSeeds; s++)
                {
                    int k = (int)(s % (uint)kitCount);
                    random.Add(PlayRandom(b, 10000 + s, b.StartKits == null ? -1 : k));
                }
                int buyerRate = (int)Math.Round(100.0 * buyer.Count(x => x.r.Won) / buyer.Count);
                int randomRate = (int)Math.Round(100.0 * random.Count(x => x.Won) / random.Count);
                var lost = Enumerable.Range(1, 5).Select(w => buyer.Count(x => !x.r.Won && x.r.Reached == w)).ToArray();
                string lostAt = string.Join(" ", Enumerable.Range(1, 5).Where(w => lost[w - 1] > 0).Select(w => $"w{w}:{lost[w - 1] * 100 / buyer.Count}%"));
                md.AppendLine($"| {level} {Levels.Name(level)} | {Levels.HpScale(level):0.00} | {kinds.Length} | {Kinds(fresh)} | {(all.Contains('K') ? "King" : "–")} | " +
                              $"{string.Join("→", waves.Select(w => w.Length))} | **{buyerRate}%** | {randomRate}% | {lostAt} |");

                detail.AppendLine($"## Level {level} — {Levels.Name(level)}");
                detail.AppendLine();
                detail.AppendLine("Waves: " + string.Join(" · ", waves.Select((w, i) => $"w{i + 1} `{w}`")));
                detail.AppendLine();
                detail.AppendLine("Share of the level's enemies: " + string.Join(", ", kinds.OrderByDescending(c => all.Count(x => x == c))
                    .Select(c => $"{Short[c]} {100 * all.Count(x => x == c) / all.Length}% ({all.Count(x => x == c)})")));
                detail.AppendLine();
                if (b.StartKits != null)
                {
                    detail.AppendLine("BuyerBot per kit: " + string.Join(", ", Enumerable.Range(0, kitCount).Select(k =>
                        $"{b.StartKits[k].Name} {100 * buyer.Count(x => x.kit == k && x.r.Won) / BuyerSeeds}%")));
                    detail.AppendLine();
                }

                // Every run of both bots: which toys were in the bag for the last battle, and how often that won.
                var runs = buyer.Select(x => x.r).Concat(random).Where(r => r.Bag != null).ToList();
                double baseRate = runs.Count(r => r.Won) / (double)runs.Count;
                var ids = runs.SelectMany(r => r.Bag.Select(s => s.Split(':')[0])).Distinct().ToList();
                detail.AppendLine($"Toys in the last bag (all {runs.Count} runs, {baseRate:P0} won):");
                detail.AppendLine();
                detail.AppendLine("| Toy | In bag | Won with | Won without | Lift |");
                detail.AppendLine("|---|---|---|---|---|");
                foreach (var id in ids.OrderByDescending(id => Rate(runs, id, true) - Rate(runs, id, false)))
                {
                    int with = runs.Count(r => Has(r, id));
                    double rw = Rate(runs, id, true), ro = Rate(runs, id, false);
                    detail.AppendLine($"| {Pretty(id)} | {100 * with / runs.Count}% | {rw:P0} | {ro:P0} | {(rw - ro) * 100:+0;-0} |");
                }
                detail.AppendLine();
                detail.AppendLine("Toy sets (attack toys of the last bag) seen at least 8 times, best first:");
                detail.AppendLine();
                detail.AppendLine("| Set | Runs | Won |");
                detail.AppendLine("|---|---|---|");
                var attackIds = new HashSet<string>(gd.Items.Where(i => i.Kind == ItemKind.Attack).Select(i => i.Id));
                var sets = runs.GroupBy(r => string.Join(",", r.Bag.Select(s => s.Split(':')[0]).Where(attackIds.Contains).Distinct().OrderBy(x => x)))
                    .Where(g => g.Count() >= 8).OrderByDescending(g => g.Count(r => r.Won) / (double)g.Count()).Take(10);
                foreach (var g in sets) detail.AppendLine($"| {Names(g.Key.Split(','))} | {g.Count()} | {g.Count(r => r.Won) * 100 / g.Count()}% |");
                var worst = runs.GroupBy(r => string.Join(",", r.Bag.Select(s => s.Split(':')[0]).Where(attackIds.Contains).Distinct().OrderBy(x => x)))
                    .Where(g => g.Count() >= 8).OrderBy(g => g.Count(r => r.Won) / (double)g.Count()).Take(3);
                detail.AppendLine();
                detail.AppendLine("Weakest sets: " + string.Join("; ", worst.Select(g => $"{Names(g.Key.Split(','))} {g.Count(r => r.Won) * 100 / g.Count()}% of {g.Count()}")));
                detail.AppendLine();
            }
            md.AppendLine();
            md.Append(detail);
            string path = $"docs/superpowers/evidence/m53-level-audit-{name}.md";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, md.ToString());
            Assert.Pass(md.ToString());
        }

        static bool Has(RunResult r, string id) => r.Bag.Any(s => s.StartsWith(id + ":", StringComparison.Ordinal));

        static double Rate(List<RunResult> runs, string id, bool with)
        {
            var g = runs.Where(r => Has(r, id) == with).ToList();
            return g.Count == 0 ? 0 : g.Count(r => r.Won) / (double)g.Count;
        }
    }
}
