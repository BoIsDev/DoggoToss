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
    /// M54 (user: "tự chơi ... tỉ lệ vượt qua màn nếu chơi 100 lần ... chọn trang bị ngẫu nhiên ... time qua màn ... các yếu tố
    /// để dễ win/lose"): bots play every level 1–20 and the report gives, per level, the win rate, the wave lost at, how long
    /// a run takes, a difficulty grade, and what the winning bags had that the losing ones did not.
    ///   random = 100 runs per level, random start kit, random affordable toys (a player trying things)
    ///   good   = BuyerBot, 32 runs per kit (a player who knows the game) — the ceiling
    ///   none   = never buys, 8 runs per kit — the floor
    /// Run: tools/run-tests.sh DoggoToss.Tests.Balance.PlaytestStats (about 15 minutes).
    /// </summary>
    [Explicit("bot playtest of all 20 levels (about 15 minutes)")]
    public class PlaytestStats
    {
        const int RandomRuns = 100, GoodSeeds = 32, NoneSeeds = 8;
        /// <summary>Estimated seconds a player spends in each Prepare (shop + bag); battles are measured.</summary>
        public const float PrepareSeconds = 25f;
        /// <summary>PLAYTEST_NAME=xyz writes m55-playtest-xyz.md / .csv instead (one report per balance pass).</summary>
        static string Name => Environment.GetEnvironmentVariable("PLAYTEST_NAME");
        public static string ReportPath => string.IsNullOrEmpty(Name) ? "docs/superpowers/evidence/m54-playtest-stats.md" : $"docs/superpowers/evidence/m55-playtest-{Name}.md";
        public static string CsvPath => string.IsNullOrEmpty(Name) ? "docs/superpowers/evidence/m54-playtest-runs.csv" : $"docs/superpowers/evidence/m55-playtest-{Name}.csv";

        static readonly Dictionary<char, string> EnemyName = new Dictionary<char, string>
        {
            { 'B', "Slime xanh" }, { 'R', "Slime đỏ" }, { 'M', "Khỉ" }, { 'C', "Gà" }, { 'Q', "Gấu mèo" }, { 'A', "Dơi" },
            { 'T', "Rùa" }, { 'O', "Heo rừng" }, { 'F', "Cá" }, { 'P', "Slime tím" }, { 'I', "Cục băng" }, { 'K', "Vua (boss)" },
            { 'G', "Khỉ đột" },
        };

        static string EN(char c) => EnemyName.TryGetValue(c, out var n) ? n : "quái con (" + c + ")";

        static string Toy(string id) => id switch
        {
            "tennis-ball" => "Bóng tennis", "bone-boomerang" => "Boomerang xương", "frisbee" => "Đĩa frisbee", "fish-toy" => "Cá đồ chơi",
            "water-balloon" => "Bóng nước", "banana-peel" => "Vỏ chuối", "bone-biscuit" => "Bánh xương", "rubber-chicken" => "Gà cao su",
            "kibble-bag" => "Túi hạt", "mud-ball" => "Bóng bùn", "rope-knot" => "Dây thừng", "treat-jar" => "Hũ bánh", _ => id,
        };

        public sealed class Run
        {
            public int Level, Kit;
            public string Style;
            public uint Seed;
            public bool Won;
            public int Reached, HpLeft, Spent;
            public float BattleSeconds;
            public Dictionary<char, int> LeakDamage = new Dictionary<char, int>();
            public char Finisher = ' ';
            public string[] Bag = new string[0]; // toy ids in the bag at the last battle
            public float AvgLevel;               // average toy level in that bag (merges)
            public int Attackers;                // attack toys in that bag
            public bool AntiAir;                 // a toy that hits flyers
            public int MaxLevel;                 // highest toy level in that bag
            public int Ads;                      // rewarded ads watched (style "ad")
        }

        public static Run Play(BalanceDef b, int level, string style, uint seed, int kit)
        {
            var flow = new RunFlow(b, seed);
            BuyerBot.ChooseKit(flow, b.StartKits == null ? -1 : kit);
            var rng = new Random((int)seed * 7919 + kit * 31 + level);
            var r = new Run { Level = level, Kit = kit, Style = style, Seed = seed };
            int ticks = 0, coinsIn = flow.Run.Coins;
            while (flow.Phase == RunPhase.Prepare)
            {
                int before = flow.Run.Coins;
                if (style == "good") BuyerBot.Prepare(flow);
                else if (style == "random") RandomShop(flow, rng);
                else if (style == "ad") // M55: the same random player, who watches the ad whenever broke and shops again
                {
                    RandomShop(flow, rng);
                    if (flow.Shop.ClaimAdCoins() > 0) { r.Ads++; RandomShop(flow, rng); }
                }
                else BuyerBot.Tidy(flow);
                r.Spent += Math.Max(0, before - flow.Run.Coins);
                var items = flow.Run.Bag.Items.ToList();
                r.Bag = items.Select(i => i.Def.Id).ToArray();
                r.AvgLevel = items.Count == 0 ? 0 : (float)items.Average(i => i.Level);
                r.Attackers = items.Count(i => i.Def.Kind == ItemKind.Attack);
                r.AntiAir = items.Any(i => i.Def.Kind == ItemKind.Attack && i.Def.Targets == TargetMask.GroundAndAir);
                r.MaxLevel = items.Count == 0 ? 0 : items.Max(i => i.Level);
                if (!flow.StartBattle()) break;
                for (int i = 0; i < 60 * 180 && flow.Phase == RunPhase.Battle; i++)
                {
                    flow.Tick();
                    ticks++;
                    var sim = flow.Battle;
                    for (int k = 0; k < sim.EventCount; k++)
                    {
                        var e = sim.Event(k);
                        if (e.Type != CombatEventType.Leak) continue;
                        r.LeakDamage.TryGetValue(e.Code, out int d);
                        r.LeakDamage[e.Code] = d + e.Amount;
                        r.Finisher = e.Code;
                    }
                }
            }
            r.Won = flow.Phase == RunPhase.Victory;
            r.Reached = flow.Wave;
            r.HpLeft = r.Won ? flow.Run.Hp : 0;
            if (r.Won) r.Finisher = ' ';
            r.BattleSeconds = ticks / 60f;
            return r;
        }

        /// <summary>Random affordable toys that fit or merge; stops at random; rerolls now and then.</summary>
        static void RandomShop(RunFlow flow, Random rng)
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
        }

        static int Pct(int part, int whole) => whole == 0 ? 0 : (int)Math.Round(100.0 * part / whole);
        static int Pct(double x) => (int)Math.Round(100 * x);

        public static string Grade(double randomWin) =>
            randomWin >= 0.70 ? "Dễ" : randomWin >= 0.50 ? "Vừa" : randomWin >= 0.30 ? "Khó" : randomWin >= 0.15 ? "Rất khó" : "Cực khó";

        static string Time(float s) => $"{(int)(s / 60)}:{(int)(s % 60):00}";

        [Test, Timeout(5400000)]
        public void PlayAllLevels()
        {
            var gd = GdV1.Build();
            var runs = new List<Run>();
            var kindsOf = new Dictionary<int, char[]>();
            var countsOf = new Dictionary<int, int[]>();
            var rngKit = new Random(54);
            // M55: PLAYTEST_SEEDS=n shifts every seed by n (a fresh set of runs to check the tuning did not fit one set).
            uint shift = uint.TryParse(Environment.GetEnvironmentVariable("PLAYTEST_SEEDS"), out var sh) ? sh : 0u;
            for (int level = 1; level <= Levels.Count; level++)
            {
                var b = Levels.Build(gd, level);
                kindsOf[level] = b.Waves.SelectMany(w => w.SpawnCodes).Distinct().ToArray();
                countsOf[level] = b.Waves.Select(w => w.SpawnCodes.Length).ToArray();
                int kits = b.StartKits?.Count ?? 1;
                for (uint s = 1; s <= RandomRuns; s++)
                {
                    int kit = rngKit.Next(kits);
                    runs.Add(Play(b, level, "random", 5000 + shift + s, kit));
                    runs.Add(Play(b, level, "ad", 5000 + shift + s, kit)); // same seed and kit: only the ad differs
                }
                for (int k = 0; k < kits; k++)
                {
                    for (uint s = 1; s <= GoodSeeds; s++) runs.Add(Play(b, level, "good", shift + s, k));
                    for (uint s = 1; s <= NoneSeeds; s++) runs.Add(Play(b, level, "none", 9000 + shift + s, k));
                }
            }

            var md = new StringBuilder();
            md.AppendLine("# M54 — Bot tự chơi 20 level: thắng/thua, thời gian, độ khó, yếu tố thắng/thua");
            md.AppendLine();
            md.AppendLine($"Tạo bởi `PlaytestStats` trên `main` hiện tại (mô phỏng không hình, đúng luật game, không hồi sinh). Mỗi level:");
            md.AppendLine($"- **Ngẫu nhiên**: {RandomRuns} lượt, chọn túi khởi đầu ngẫu nhiên, mua đồ ngẫu nhiên trong số đồ đủ tiền và vừa ba lô (có lúc dừng sớm, có lúc reroll) — giống người chơi đang thử.");
            md.AppendLine($"- **Giỏi**: bot mua hợp lý (BuyerBot), {GoodSeeds} lượt mỗi túi — mức trần.");
            md.AppendLine($"- **Không mua**: chỉ túi khởi đầu, {NoneSeeds} lượt mỗi túi — mức sàn.");
            md.AppendLine($"Tổng {runs.Count} lượt. Thời gian trận đo từ mô phỏng (60 tick/giây); thời gian qua màn = các trận + ước {PrepareSeconds:0} giây chuẩn bị mỗi wave.");
            md.AppendLine();
            md.AppendLine("Độ khó (theo tỉ lệ thắng của lượt ngẫu nhiên): Dễ ≥70% · Vừa 50–69% · Khó 30–49% · Rất khó 15–29% · Cực khó <15%.");
            md.AppendLine();

            md.AppendLine("## 1. Bảng tổng theo level");
            md.AppendLine();
            md.AppendLine("| Level | Độ khó | Thắng / 100 lượt ngẫu nhiên | Mục tiêu | Lệch | Thắng khi build đúng* | Thắng khi xem QC** | Thua ở wave | Bot giỏi thắng | Không mua thắng | Thời gian qua màn (thắng) | Thời gian lượt thua | HP còn khi thắng | Số lần thử TB để thắng |");
            md.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            var seen = new HashSet<char>();
            int hits = 0;
            for (int level = 1; level <= Levels.Count; level++)
            {
                var rnd = runs.Where(r => r.Level == level && r.Style == "random").ToList();
                var g = runs.Where(r => r.Level == level && r.Style == "good").ToList();
                var n = runs.Where(r => r.Level == level && r.Style == "none").ToList();
                var won = rnd.Where(r => r.Won).ToList();
                var lost = rnd.Where(r => !r.Won).ToList();
                double wr = won.Count / (double)rnd.Count;
                string tWin = won.Count == 0 ? "–" : Time(won.Average(r => r.BattleSeconds) + 5 * PrepareSeconds);
                string tLose = lost.Count == 0 ? "–" : Time(lost.Average(r => r.BattleSeconds + r.Reached * PrepareSeconds));
                int target = Pct(LevelTargets.RandomWin[level - 1]);
                var right = rnd.Where(RightBuild).ToList();
                var ad = runs.Where(r => r.Level == level && r.Style == "ad").ToList();
                int adWin = Pct(ad.Count(r => r.Won), ad.Count);
                hits += Math.Abs(won.Count * 100 / rnd.Count - target) <= Pct(LevelTargets.Tolerance) ? 1 : 0;
                md.AppendLine($"| {level} {Levels.Name(level)} | **{Grade(wr)}** | **{won.Count}** | {target}% | {won.Count * 100 / rnd.Count - target:+0;-0} | " +
                              $"{(right.Count == 0 ? "–" : Pct(right.Count(r => r.Won), right.Count) + "% (" + right.Count + ")")} | {adWin}% ({adWin - won.Count * 100 / rnd.Count:+0;-0}, {ad.Average(r => r.Ads):0.0} QC) | {LostAt(rnd)} | {Pct(g.Count(r => r.Won), g.Count)}% | " +
                              $"{Pct(n.Count(r => r.Won), n.Count)}% | {tWin} | {tLose} | {(won.Count == 0 ? "–" : won.Average(r => r.HpLeft).ToString("0"))} | " +
                              $"{(wr <= 0 ? "chưa thắng" : (1 / wr).ToString("0.0"))} |");
            }
            md.AppendLine();
            md.AppendLine("Số lần thử TB để thắng = 1 ÷ tỉ lệ thắng ngẫu nhiên. HP tối đa của Doggo: " + gd.Economy.StartHp + ".");
            md.AppendLine("\\* Build đúng = lượt ngẫu nhiên mà ba lô trận cuối có đồ bắn được quái bay và ít nhất một đồ đã ghép lên cấp 2 (số trong ngoặc: bao nhiêu lượt như vậy).");
            md.AppendLine("\\*\\* Xem QC = cùng người chơi ngẫu nhiên đó (cùng seed, cùng bộ khởi đầu) nhưng mỗi khi hết tiền thì xem quảng cáo nhận vàng rồi mua tiếp (trong ngoặc: chênh so với không xem, và số QC xem trung bình một lượt).");
            md.AppendLine();
            md.AppendLine($"**Trúng mục tiêu (±{Pct(LevelTargets.Tolerance)} điểm): {hits}/{Levels.Count} level.**");
            md.AppendLine();

            md.AppendLine("## 2. Quái theo level");
            md.AppendLine();
            md.AppendLine("| Level | Số quái w1→w5 | Số loại | Loại mới | Quái gây mất máu nhiều nhất (lượt ngẫu nhiên) |");
            md.AppendLine("|---|---|---|---|---|");
            for (int level = 1; level <= Levels.Count; level++)
            {
                var fresh = kindsOf[level].Where(c => !seen.Contains(c)).ToArray();
                foreach (var c in kindsOf[level]) seen.Add(c);
                var per = Sum(runs.Where(r => r.Level == level && r.Style == "random"));
                int sum = Math.Max(1, per.Values.Sum());
                md.AppendLine($"| {level} | {string.Join("→", countsOf[level])} | {kindsOf[level].Length} | {(fresh.Length == 0 ? "–" : string.Join(", ", fresh.Select(EN)))} | " +
                              $"{string.Join(", ", per.OrderByDescending(x => x.Value).Take(3).Select(x => $"{EN(x.Key)} {Pct(x.Value, sum)}%"))} |");
            }
            md.AppendLine();

            var rndAll = runs.Where(r => r.Style == "random").ToList();
            md.AppendLine("## 3. Yếu tố dễ thắng / dễ thua (mọi lượt ngẫu nhiên, 20 level)");
            md.AppendLine();
            md.AppendLine("So tỉ lệ thắng của các lượt có / không có yếu tố đó (ba lô lúc vào trận cuối). Chênh lệch dương = giúp thắng.");
            md.AppendLine();
            md.AppendLine("| Yếu tố | Có | Thắng khi có | Thắng khi không | Chênh lệch |");
            md.AppendLine("|---|---|---|---|---|");
            void Factor(string name, Func<Run, bool> has)
            {
                var with = rndAll.Where(has).ToList();
                var without = rndAll.Where(r => !has(r)).ToList();
                double a = with.Count == 0 ? 0 : with.Count(r => r.Won) / (double)with.Count;
                double z = without.Count == 0 ? 0 : without.Count(r => r.Won) / (double)without.Count;
                md.AppendLine($"| {name} | {Pct(with.Count, rndAll.Count)}% lượt | {Pct(a)}% | {Pct(z)}% | {(a - z) * 100:+0;-0} điểm |");
            }
            double medianSpent = Median(rndAll.Select(r => (double)r.Spent));
            Factor("Có đồ bắn được quái bay", r => r.AntiAir);
            Factor("Cấp đồ TB ≥ 2 (đã ghép nhiều)", r => r.AvgLevel >= 2f);
            Factor("Từ 4 đồ tấn công trở lên", r => r.Attackers >= 4);
            Factor($"Tiêu nhiều xu (≥ {medianSpent:0}, trung vị)", r => r.Spent >= medianSpent);
            md.AppendLine();
            md.AppendLine("Từng món đồ (có trong ba lô trận cuối):");
            md.AppendLine();
            md.AppendLine("| Món | Có trong | Thắng khi có | Thắng khi không | Chênh lệch |");
            md.AppendLine("|---|---|---|---|---|");
            foreach (var id in rndAll.SelectMany(r => r.Bag).Distinct()
                         .OrderByDescending(id => RateWith(rndAll, id, true) - RateWith(rndAll, id, false)))
            {
                double a = RateWith(rndAll, id, true), z = RateWith(rndAll, id, false);
                md.AppendLine($"| {Toy(id)} | {Pct(rndAll.Count(r => r.Bag.Contains(id)), rndAll.Count)}% lượt | {Pct(a)}% | {Pct(z)}% | {(a - z) * 100:+0;-0} điểm |");
            }
            md.AppendLine();
            md.AppendLine("Quái làm thua nhiều nhất (mọi lượt ngẫu nhiên):");
            md.AppendLine();
            md.AppendLine("| Quái | % máu bị mất do nó | % lượt thua nó ra đòn cuối |");
            md.AppendLine("|---|---|---|");
            var total = Sum(rndAll);
            int all = Math.Max(1, total.Values.Sum());
            var lostAll = rndAll.Where(r => !r.Won).ToList();
            foreach (var kv in total.OrderByDescending(x => x.Value))
                md.AppendLine($"| {EN(kv.Key)} | {Pct(kv.Value, all)}% | {Pct(lostAll.Count(r => r.Finisher == kv.Key), lostAll.Count)}% |");
            md.AppendLine();

            md.AppendLine("## 4. Theo túi khởi đầu (bot giỏi / ngẫu nhiên)");
            md.AppendLine();
            md.AppendLine("| Level | Túi 1 | Túi 2 | Túi 3 |");
            md.AppendLine("|---|---|---|---|");
            for (int level = 1; level <= Levels.Count; level++)
            {
                var b = Levels.Build(gd, level);
                int kits = b.StartKits?.Count ?? 1;
                var cells = Enumerable.Range(0, kits).Select(k =>
                {
                    string name = b.StartKits == null ? "Khởi đầu GD" : b.StartKits[k].Name;
                    var g = runs.Where(r => r.Level == level && r.Style == "good" && r.Kit == k).ToList();
                    var rr = runs.Where(r => r.Level == level && r.Style == "random" && r.Kit == k).ToList();
                    return $"{name}: {Pct(g.Count(r => r.Won), g.Count)}% / {Pct(rr.Count(r => r.Won), rr.Count)}%";
                }).ToList();
                while (cells.Count < 3) cells.Add("–");
                md.AppendLine($"| {level} | {string.Join(" | ", cells)} |");
            }
            md.AppendLine();
            md.AppendLine($"Mọi lượt chơi: `{CsvPath}`.");

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, md.ToString());
            var csv = new StringBuilder("level,style,kit,seed,won,reached_wave,hp_left,battle_seconds,spent,avg_level,attackers,anti_air,finisher,bag,leak_damage\n");
            foreach (var r in runs)
                csv.Append($"{r.Level},{r.Style},{r.Kit},{r.Seed},{(r.Won ? 1 : 0)},{r.Reached},{r.HpLeft},{r.BattleSeconds:0.0},{r.Spent},{r.AvgLevel:0.00},{r.Attackers}," +
                           $"{(r.AntiAir ? 1 : 0)},{r.Finisher},\"{string.Join(" ", r.Bag)}\",\"{string.Join(" ", r.LeakDamage.Select(kv => kv.Key + ":" + kv.Value))}\"\n");
            File.WriteAllText(CsvPath, csv.ToString().Replace(",0.0,", ",0.0,"));
            Assert.Pass(md.ToString());
        }

        /// <summary>M55: a bag that answers flyers and has merged at least once.</summary>
        public static bool RightBuild(Run r) => r.AntiAir && r.MaxLevel >= 2;

        static Dictionary<char, int> Sum(IEnumerable<Run> runs)
        {
            var d = new Dictionary<char, int>();
            foreach (var r in runs) foreach (var kv in r.LeakDamage) { d.TryGetValue(kv.Key, out int x); d[kv.Key] = x + kv.Value; }
            return d;
        }

        static double RateWith(List<Run> runs, string id, bool with)
        {
            var g = runs.Where(r => r.Bag.Contains(id) == with).ToList();
            return g.Count == 0 ? 0 : g.Count(r => r.Won) / (double)g.Count;
        }

        static double Median(IEnumerable<double> xs)
        {
            var a = xs.OrderBy(x => x).ToArray();
            return a.Length == 0 ? 0 : a[a.Length / 2];
        }

        static string LostAt(List<Run> runs)
        {
            var parts = Enumerable.Range(1, 5).Select(w => (w, n: runs.Count(r => !r.Won && r.Reached == w))).Where(x => x.n > 0)
                .Select(x => $"w{x.w}: {Pct(x.n, runs.Count)}%");
            var s = string.Join(", ", parts);
            return s.Length == 0 ? "–" : s;
        }
    }
}
