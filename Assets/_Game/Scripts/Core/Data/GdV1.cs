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
                sellRatio: 0.75f, rerollBase: 2));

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
            new EnemyDef("slime-red", 'R', "Red Slime", .8f, 0, 1.15f, 0, 20, 1, false),
            new EnemyDef("monkey", 'M', "Monkey", .9f, 0, 1.1f, 0, 20, 2, false),
            new EnemyDef("chicken", 'C', "Chicken", .7f, 0, 1.375f, 0, 20, 3, false),
            new EnemyDef("raccoon", 'Q', "Raccoon", 1f, 0, 1f, 0, 20, 3, false),
            new EnemyDef("bat", 'A', "Bat", .45f, 0, 1.3f, 0, 20, 3, true),
            new EnemyDef("turtle", 'T', "Turtle", 1.3f, 0, .75f, 3, 40, 4, false),
            new EnemyDef("boar", 'O', "Boar", 1.4f, 0, .9f, 0, 40, 4, false),
            new EnemyDef("fish", 'F', "Jumping Fish", .8f, 0, 1f, 0, 20, 4, false),
            new EnemyDef("slime-purple", 'P', "Purple Slime", 1.2f, 0, .9f, 0, 20, 4, false),
            new EnemyDef("ice-cube", 'I', "Ice Cube", 1.1f, 0, .9f, 1, 20, 5, false),
            new EnemyDef("gorilla", 'K', "Gorilla King", 0f, 1450, .75f, 0, 60, 5, false),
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
