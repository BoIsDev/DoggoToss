using System;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>
    /// M14: the five hand-made levels of the vertical slice. Level 1 is the GD run untouched; levels 2–5 keep the GD
    /// items, shop and economy and change only the waves (bigger, with the level's twist arriving early) and an HP scale
    /// picked from BuyerBot win rates (LevelBalanceTests). M47: levels 6–20 are generated from levels 2–5 (LevelGen),
    /// M55: every level's HP scale comes from LevelTable (LevelSawtoothTuner).
    /// </summary>
    public static class Levels
    {
        public const int Count = 20;
        /// <summary>M47: levels 1..HandMade are written by hand; the rest come from <see cref="LevelGen"/>.</summary>
        public const int HandMade = 5;
        /// <summary>M39 (user): bats dash from this level on.</summary>
        public const int DashFromLevel = 3;

        /// <summary>M51 (user: the fish "does not look right"): kinds kept out of the game for now. Each one in a wave
        /// is played by the stand-in below (the red slime: the fish's HP and about its pace), and the Collection skips it.
        /// Empty the string to bring them back.</summary>
        public const string Hidden = "F";
        public const char HiddenStandIn = 'R';

        public static bool IsHidden(char code) => Hidden.IndexOf(code) >= 0;

        /// <summary>The wave with every hidden kind swapped for its stand-in.</summary>
        public static string Unhide(string codes)
        {
            foreach (var h in Hidden) codes = codes.Replace(h, HiddenStandIn);
            return codes;
        }

        public static int Clamp(int level) => Math.Max(1, Math.Min(Count, level));

        static readonly string[] Names =
        {
            "Backyard", "Night Flyers", "Shell Shock", "Slippery Tricks", "Last Stand",
            "Bat Cave", "Hard Shells", "Sticky Business", "Stampede",
            "Moonlit Wings", "Iron Shells", "Splash Zone", "King's Guard",
            "Bat Storm", "Rock Wall", "Slime Party", "Royal Rumble",
            "Fortress", "Trick Shot", "Final Showdown",
        };

        static readonly string[] Twists =
        {
            "Throw toys, stop the slimes!",
            "Bats fly in early - only Frisbee & Kibble hit",
            "Tough shells: turtles and boars - then the King",
            "Purple slimes split, chickens rush in",
            "Raccoons and ice join everyone - then the King",
            "More bats, sooner - keep anti-air ready",
            "Thicker shells: bring heavy hitters",
            "Slimes split even more",
            "A bigger crowd of everything",
            "The night sky fills with bats",
            "Turtles, boars and ice in big numbers",
            "Tricky slimes everywhere",
            "The King brings his whole army",
            "Wave after wave of bats",
            "A wall of shells - hit hard",
            "Purple slimes split all over",
            "Everyone joins the fight",
            "The toughest shells yet",
            "Every trick at once",
            "The biggest army - beat the King!",
        };

        /// <summary>
        /// M53 (user: too many kinds too early, the King on every level): the five hand-made levels, one enemy code per
        /// char. Each level brings at most two new kinds and the King only closes levels 3–5:
        /// L1 slimes + monkey · L2 + bats · L3 + turtle, boar, King · L4 + purple slime, chicken · L5 + raccoon, ice.
        /// </summary>
        static readonly string[][] Waves =
        {
            new[] { "BBRBRBRB", "BRBBRBRBRB", "BRMBRBMRBRBR", "BRMBRMBRBMRBRB", "RMBRMBRMBRMBRBMR" },
            new[] { "BBRBRBRBRB", "BRABRMBRBRMB", "BRMABRMBRBAMBR", "BRMAABRMBRMBRAMB", "RMAABRMBRMAABRMBRB" },
            new[] { "BBRTBRBRTBR", "BRTBMRBORBTR", "BRMTBOBRMTAOBR", "BRMTOABRTMORBTMO", "RMTOABBTMORTABOMRK" },
            new[] { "BBRPBRPBRBR", "BRMCBMPRCBMRP", "BRMCPAAPBMTRCP", "BRMTCAOPBMPTCPOA", "RMCAPAOTPCBRMPCTOK" },
            new[] { "BBRMBRCBRQB", "BRMABOMRFBMPRA", "BRMCQAAATBMRCOIP", "BRMTCQOFPAIBMTCPOF", "RMCAAAQTOPIRMCIFAPOTK" },
        };

        // M37/M40 (measured by EconomyReportTests; M40: the bat dashes in close from L3, M41: the bat dashes all the way in, L4 1.0, L5 0.69) — BuyerBot wins about
        // L1 78%, L2 62%, L3 52%, L4 43%, L5 41%. L2 and L5 are steep (bats; the King): small steps there.
        // M44: levels 2–5 start from a chosen kit and no longer get the GD first shop's frisbee; re-measured per kit
        // (KitTuning, then EconomyReportTests): L2 0.62, L3 0.87, L4 0.90, L5 0.50 (the King's level leans on the shop).
        // M53 (new waves; LadderSweep, BuyerBot 48 seeds a kit): L1 is slimes and monkeys only, so its enemies get more HP
        // (1.57 ≈ 88%); bats are L2's wall (M55, from the M54 report: 0.64, a learner wins ~59% instead of 42%; BuyerBot ~90%); L3 adds shells and the King (0.95 ≈ 61%); L4 0.68 ≈ 52% (new kits); L5 0.42 ≈ 44%. Above ~0.70 L4 falls off a cliff (33%).
        /// <summary>M53: level 1 wave 1 HP scale (the pre-M53 level 1 scale): the start bag wins it alone.</summary>
        public const float FirstBattleHp = 0.86f;

        /// <summary>
        /// M55 (user: "tự cân bằng mọi thứ"): from level 2 a bat that gets through takes this much HP instead of the GD's 20.
        /// Bats took 90% of the HP lost in the M54 bot playtest (only Frisbee and Kibble hit them), so the other kinds never
        /// mattered; with less from bats the HP scale rises and the ground kinds become a threat too. Level 1 keeps the GD.
        /// </summary>
        public const int BatLeakFromL2 = 8;

        public static string Name(int level) => Names[Clamp(level) - 1];
        public static string Twist(int level) => Twists[Clamp(level) - 1];
        public static float HpScale(int level)
        {
            level = Clamp(level);
            return LevelTable.HpScales[level - 1]; // M55: every level's HP scale comes from the tuner
        }

        static readonly string[][] Generated = new string[Count + 1][];

        /// <summary>The level's five waves, one enemy code per char.</summary>
        public static string[] WaveCodes(int level)
        {
            level = Clamp(level);
            if (level <= HandMade) return Waves[level - 1].Select(Unhide).ToArray();
            return Generated[level] ??= LevelGen.Waves(level, WaveCodes(LevelGen.Template(level)));
        }

        public static BalanceDef Build(BalanceDef gd, int level) => Build(gd, level, HpScale(level));

        /// <summary>Same with an explicit HP scale (the balance check measures around it).</summary>
        public static BalanceDef Build(BalanceDef gd, int level, float hpScale)
        {
            level = Clamp(level);
            // M53: level 1 has its own waves too (the GD's had every kind and the King); its shop and economy stay the GD's.
            // M53: level 1's first battle (the tutorial's) keeps the old soft HP, so the start bag always wins it.
            var waves = WaveCodes(level).Select((codes, i) => new WaveDef(i + 1, codes, level == 1 && i == 0 ? Math.Min(hpScale, FirstBattleHp) : hpScale));
            // M39 (user): from level 3 the bat has its dash.
            // M55: from level 2 a bat's leak hurts less (BatLeakFromL2).
            var enemies = level < 2 ? gd.Enemies : gd.Enemies.Select(e => e.Code != 'A' ? e
                : new EnemyDef(e.Id, e.Code, e.Name, e.HpFactor, e.FixedHp, e.SpeedFactor, e.Armor, BatLeakFromL2, e.FromWave,
                    e.Flying, level >= DashFromLevel ? e.Skills | EnemySkill.DashOnce : e.Skills, e.IsSummon)).ToList();
            // M44: levels 2–5 start from a chosen kit and roll the smart shop; level 1 stays the GD run.
            return new BalanceDef(gd.Version, gd.Items, enemies, waves, gd.Economy, gd.Combat, gd.Shop,
                LevelKits.For(level), level >= 2 ? ShopRules.Smart : null);
        }
    }
}
