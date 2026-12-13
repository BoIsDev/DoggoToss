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
        /// <summary>M39 (user): bats dash from this level on.</summary>
        public const int DashFromLevel = 3;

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

        // M37/M40 (measured by EconomyReportTests; M40: the bat dashes in close from L3, M41: the bat dashes all the way in, L4 1.0, L5 0.69) — BuyerBot wins about
        // L1 78%, L2 62%, L3 52%, L4 43%, L5 41%. L2 and L5 are steep (bats; the King): small steps there.
        // M44: levels 2–5 start from a chosen kit and no longer get the GD first shop's frisbee; re-measured per kit
        // (KitTuning, then EconomyReportTests): L2 0.62, L3 0.87, L4 0.90, L5 0.50 (the King's level leans on the shop).
        static readonly float[] HpScales = { 0.86f, 0.62f, 0.87f, 0.90f, 0.50f };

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
            // M39 (user): from level 3 the bat has its dash.
            var enemies = level < DashFromLevel ? gd.Enemies : gd.Enemies.Select(e => e.Code != 'A' ? e
                : new EnemyDef(e.Id, e.Code, e.Name, e.HpFactor, e.FixedHp, e.SpeedFactor, e.Armor, e.LeakDamage, e.FromWave,
                    e.Flying, e.Skills | EnemySkill.DashOnce, e.IsSummon)).ToList();
            // M44: levels 2–5 start from a chosen kit and roll the smart shop; level 1 stays the GD run.
            return new BalanceDef(gd.Version, gd.Items, enemies, waves, gd.Economy, gd.Combat, gd.Shop,
                LevelKits.For(level), level >= 2 ? ShopRules.Smart : null);
        }
    }
}
