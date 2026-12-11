using System.Collections.Generic;

namespace DoggoToss.Core
{
    /// <summary>
    /// Balance v1, copied from the Doggo Toss GD (zoo-shoot-game-docs.vercel.app/gd.html, 29/09/2026).
    /// The only place GD numbers live in code. Enemy skill parameters are added in M3 with the code that uses them.
    /// </summary>
    public static class GdV1
    {
        const float Range = 0.68f;

        public static BalanceDef Build() => new BalanceDef(1, Items(), Enemies(), Waves(),
            new EconomyDef(startCoins: 18, startHp: 100, waveRewards: new[] { 14, 16, 18, 20 },
                sellRatio: 0.75f, rerollBase: 2),
            Combat(),
            Shop());

        /// <summary>GD 5.1–5.2.</summary>
        static ShopDef Shop() => new ShopDef(
            firstShop: new[] { "tennis-ball", "bone-biscuit", "frisbee" },
            unlockWave: new Dictionary<string, int>
            {
                { "tennis-ball", 1 }, { "bone-boomerang", 1 }, { "frisbee", 1 }, { "fish-toy", 1 },
                { "water-balloon", 1 }, { "banana-peel", 1 }, { "bone-biscuit", 1 },
                { "rubber-chicken", 2 }, { "kibble-bag", 2 }, { "rope-knot", 2 },
                { "mud-ball", 3 }, { "treat-jar", 3 },
            },
            cardCount: 3,
            antiAirGuaranteeWave: 3, antiAirGuaranteeItem: "frisbee", antiAirGuaranteeSlot: 2);

        static CombatDef Combat() => new CombatDef
        {
            // Field & path (GD 6.1). Convergence: lane kept until p 0.55, then lerp to y 0.70 at p 1 [Claude reading].
            DoggoX = 0.16f, DoggoY = 0.70f,
            PathStartX = 1.08f, PathEndX = 0.28f,
            LaneY = new[] { 0.53f, 0.68f, 0.83f },
            ConvergeFromP = 0.55f, ConvergeY = 0.70f,
            BaseSpeed = 0.0384f,
            FieldMinX = 0f, FieldMaxX = 1.12f, FieldMinY = 0.45f, FieldMaxY = 0.95f, // [Claude] GD gives no edge numbers
            // Throwing (GD 6.1)
            ThrowMotion = 0.9583f, ThrowRelease = 0.625f,
            StartOffset = 0.3f, StartOffsetStep = 0.28f,
            // Damage (GD 4.2)
            CritCap = 0.5f, CritMultiplier = 2f,
            // Projectiles (GD 4.2, 6.2)
            ArcDuration = 0.48f, ArcHeight = 0.13f,
            PierceDuration = 0.85f, PierceCurve = 0.018f, PierceRadius = 0.055f,
            TennisHopDuration = 0.24f, TennisHopHeight = 0.07f, TennisHopRadius = 0.32f, TennisHopFactor = 0.72f,
            WaterRadius = 0.18f, WaterSlow = 0.5f,
            BoneHealCapPerWave = 10,
            // Enemies & waves (GD 7, 8)
            EnrageHpRatio = 0.5f, EnrageSpeedMul = 1.3f,
            SpawnGap = 1.5f, FlyerGroupGap = 0.25f, BossGap = 2f,
            RunWaveCount = 5,
            // M3 weapons (GD 4.2, 6.2). PelletRadius reuses the 0.055 sweep radius of GD 6.2 [Claude].
            TrapLife = 7f, TrapRadius = 0.09f,
            ChickenRadius = 0.12f, ChickenStun = 0.25f,
            KibbleSpreadDeg = 30f, KibbleSpeed = 1.4f, KibbleMaxDistance = 0.45f, PelletRadius = 0.055f,
            MudWeakenDuration = 4f, MudDotTicks = 4, MudDotInterval = 1f, MudDotBase = 2f,
            RopePull = 0.03f,
            // M3 enemies (GD 5.1, 6.4, 7)
            BoarChargeAtP = 0.32f, BoarChargeMul = 2.5f, BoarChargeDuration = 1.5f,
            BatDashAtP = 0.70f, BatWindup = 0.45f, BatDashMul = 7f, BatDashTime = 0.6f, BatBrakeMul = 0.3f, BatBrakeTime = 0.25f, // M39 [Claude]
            FishJumpInterval = 3f, FishJumpDuration = 0.4f, FishJumpDistance = 0.05f,
            SplitCount = 2, SummonCount = 2, SummonThresholds = new[] { 0.6f, 0.3f },
            BossControlFactor = 0.5f, ArmoredPushFactor = 0.5f,
            RaccoonPenalty = 3,
        };

        static IEnumerable<ItemDef> Items() => new[]
        {
            Attack("tennis-ball", "Tennis Ball", Footprint.Rect(1, 1), 6, 12f, 1.15f, Range, TargetMask.Ground,
                (StatKeys.MaxTargets, new[] { 3f, 3f, 4f, 4f }),
                (StatKeys.MaxBounces, new[] { 2f, 2f, 3f, 3f }),
                (StatKeys.CritChance, new[] { .10f, .10f, .10f, .10f })),
            Attack("bone-boomerang", "Bone Boomerang", Footprint.L3, 9, 12f, 2.8f, Range, TargetMask.Ground,
                (StatKeys.HealPerKill, new[] { 1f, 2f, 3f, 4f })),
            Attack("frisbee", "Frisbee", Footprint.Rect(2, 2), 10, 16f, 2.4f, Range, TargetMask.GroundAndAir),
            Attack("fish-toy", "Fish Toy", Footprint.Rect(2, 1), 7, 22f, 1.8f, Range, TargetMask.Ground,
                (StatKeys.CritChance, new[] { .15f, .20f, .25f, .30f })),
            Attack("water-balloon", "Water Balloon", Footprint.Rect(1, 1), 9, 7f, 3f, Range, TargetMask.Ground,
                (StatKeys.SlowDuration, new[] { 2.2f, 2.5f, 2.8f, 3.1f })),
            Attack("banana-peel", "Banana Peel", Footprint.Rect(2, 2), 8, 8f, 3.2f, Range, TargetMask.Ground,
                (StatKeys.RootDuration, new[] { 1f, 1.2f, 1.4f, 1.6f })),
            Attack("rubber-chicken", "Rubber Chicken", Footprint.Rect(1, 2), 8, 8f, 2.6f, Range, TargetMask.Ground,
                (StatKeys.PushDistance, new[] { .04f, .05f, .06f, .07f })),
            Attack("kibble-bag", "Kibble Bag", Footprint.Rect(2, 2), 10, 6f, 2.2f, 0.45f, TargetMask.GroundAndAir,
                (StatKeys.Pellets, new[] { 5f, 6f, 7f, 8f })),
            Attack("mud-ball", "Mud Ball", Footprint.Rect(1, 1), 7, 6f, 2f, Range, TargetMask.Ground,
                (StatKeys.Weaken, new[] { .25f, .30f, .35f, .40f })),
            Attack("rope-knot", "Rope Knot", Footprint.Rect(2, 1), 9, 10f, 3.4f, Range, TargetMask.Ground,
                (StatKeys.RootDuration, new[] { 1.2f, 1.4f, 1.6f, 1.8f })),
            Support("bone-biscuit", "Bone Biscuit", Footprint.Rect(2, 1), 7,
                (StatKeys.CdReduction, new[] { .20f, .25f, .30f, .35f })),
            Support("treat-jar", "Treat Jar", Footprint.Rect(2, 2), 10,
                (StatKeys.DmgBonus, new[] { .25f, .35f, .45f, .55f }),
                (StatKeys.CritBonus, new[] { .05f, .08f, .11f, .14f })),
        };

        static IEnumerable<EnemyDef> Enemies() => new[]
        {
            new EnemyDef("slime-blue", 'B', "Blue Slime", 1f, 0, 1f, 0, 20, 1, false),
            new EnemyDef("slime-red", 'R', "Red Slime", .8f, 0, 1.15f, 0, 20, 1, false, EnemySkill.EnrageBelowHalf),
            new EnemyDef("monkey", 'M', "Monkey", .9f, 0, 1.1f, 0, 20, 2, false, EnemySkill.DodgeFirstHit),
            new EnemyDef("chicken", 'C', "Chicken", .7f, 0, 1.375f, 0, 20, 3, false),
            new EnemyDef("raccoon", 'Q', "Raccoon", 1f, 0, 1f, 0, 20, 3, false, EnemySkill.StealsReward),
            new EnemyDef("bat", 'A', "Bat", .45f, 0, 1.3f, 0, 20, 3, true),
            new EnemyDef("turtle", 'T', "Turtle", 1.3f, 0, .75f, 3, 40, 4, false, EnemySkill.Armored),
            new EnemyDef("boar", 'O', "Boar", 1.4f, 0, .9f, 0, 40, 4, false, EnemySkill.ChargeOnce),
            new EnemyDef("fish", 'F', "Jumping Fish", .8f, 0, 1f, 0, 20, 4, false, EnemySkill.Jumper),
            new EnemyDef("slime-purple", 'P', "Purple Slime", 1.2f, 0, .9f, 0, 20, 4, false, EnemySkill.SplitOnDeath),
            new EnemyDef("ice-cube", 'I', "Ice Cube", 1.1f, 0, .9f, 1, 20, 5, false, EnemySkill.ImmuneControl),
            new EnemyDef("gorilla", 'K', "Gorilla King", 0f, 1450, .75f, 0, 60, 5, false, EnemySkill.BossSummons | EnemySkill.Boss),
            // Spawned by others (GD 7.2), never in a schedule:
            new EnemyDef("slime-child", 'p', "Slime Child", .3f, 0, 1.2f, 0, 10, 4, false, EnemySkill.None, isSummon: true),
            new EnemyDef("monkey-summon", 'm', "Summoned Monkey", .5f, 0, 1.1f, 0, 20, 5, false, EnemySkill.DodgeFirstHit, isSummon: true),
        };

        static IEnumerable<WaveDef> Waves() => new[]
        {
            new WaveDef(1, "BBRBRBRB"),
            new WaveDef(2, "BRMBMRBMRB"),
            new WaveDef(3, "BRMCQAAABMRC"),
            new WaveDef(4, "BRMTCQOFPBMTCP"),
            new WaveDef(5, "RMCAAAQTOPIRMCIK"),
        };

        static ItemDef Attack(string id, string name, Footprint fp, int price, float dmg, float cd, float range,
            TargetMask targets, params (string key, float[] values)[] stats) =>
            new ItemDef(id, name, ItemKind.Attack, fp, price, dmg, cd, range, targets, ToDict(stats));

        static ItemDef Support(string id, string name, Footprint fp, int price,
            params (string key, float[] values)[] stats) =>
            new ItemDef(id, name, ItemKind.Support, fp, price, 0f, 0f, 0f, TargetMask.None, ToDict(stats));

        static Dictionary<string, float[]> ToDict((string key, float[] values)[] stats)
        {
            var d = new Dictionary<string, float[]>();
            foreach (var (key, values) in stats) d[key] = values;
            return d;
        }
    }
}
