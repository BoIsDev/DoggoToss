using System;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>
    /// M14: the five hand-made levels of the vertical slice. Level 1 is the GD run untouched; levels 2–5 keep the GD
    /// items, shop and economy and change only the waves (bigger, with the level's twist arriving early) and an HP scale
    /// picked from BuyerBot win rates (LevelBalanceTests).
    /// </summary>
    public static class Levels
    {
        public const int Count = 5;

        public static int Clamp(int level) => Math.Max(1, Math.Min(Count, level));

        static readonly string[] Names = { "Backyard", "Night Flyers", "Shell Shock", "Slippery Tricks", "Last Stand" };

        static readonly string[] Twists =
        {
            "Throw toys, stop the slimes!",
            "Bats fly in early - only Frisbee & Kibble hit",
            "Tough shells: turtles, boars and ice",
            "Fish jump, slimes split in two",
            "Everything at once - then the King",
        };

        /// <summary>Levels 2–5 (level 1 reads the GD waves). One enemy code per char; the King closes wave 5.</summary>
        static readonly string[][] Waves =
        {
            null,
            new[] { "BBRBRQBRBR", "BRAMBRQBMRBR", "BRMCQAAABQMRCB", "BRMTCQAOFPBAMTCP", "RMCAAAQTBOPIRAMCIK" },
            new[] { "BBRTBRBRTB", "BRMTBOMRBTRB", "BRMCTIOAABTRCI", "BRMTCQOTFPIBMTOCP", "RMCTAAIQTOPIRTMCIOK" },
            new[] { "BBRPBRPBRB", "BRMFBMPRFBMRP", "BRMCFQAAPBMFRCP", "BRMTCQOFPFBMPTCPF", "RMCAFAQTOPFIRMPCIFK" },
            new[] { "BBRMBRCBRQB", "BRMABOMRFBMPRA", "BRMCQAAATBMRCOIP", "BRMTCQOFPAIBMTCPOF", "RMCAAAQTOPIRMCIFAPOTK" },
        };

        // BuyerBot win rates (48 seeds) at these scales: L1 40%, L2 ~35% (bats + raccoons hit hard: softer HP), L3 27%, L4 23%, L5 23%.
        static readonly float[] HpScales = { 1f, 0.88f, 1.1f, 1.15f, 0.95f };

        public static string Name(int level) => Names[Clamp(level) - 1];
        public static string Twist(int level) => Twists[Clamp(level) - 1];
        public static float HpScale(int level) => HpScales[Clamp(level) - 1];

        public static BalanceDef Build(BalanceDef gd, int level) => Build(gd, level, HpScale(level));

        /// <summary>Same with an explicit HP scale (the balance check measures around it).</summary>
        public static BalanceDef Build(BalanceDef gd, int level, float hpScale)
        {
            level = Clamp(level);
            var waves = level == 1
                ? gd.Waves.Select(w => new WaveDef(w.Number, w.SpawnCodes, hpScale))
                : Waves[level - 1].Select((codes, i) => new WaveDef(i + 1, codes, hpScale));
            return new BalanceDef(gd.Version, gd.Items, gd.Enemies, waves, gd.Economy, gd.Combat, gd.Shop);
        }
    }
}
