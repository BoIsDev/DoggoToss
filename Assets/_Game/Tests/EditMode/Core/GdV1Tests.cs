using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class GdV1Tests
    {
        static readonly BalanceDef B = GdV1.Build();

        [Test]
        public void Counts_12Items_12Enemies_5Waves_Version1()
        {
            Assert.That(B.Items.Count, Is.EqualTo(12));
            Assert.That(B.Enemies.Count(e => !e.IsSummon), Is.EqualTo(12));
            Assert.That(B.Enemies.Count(e => e.IsSummon), Is.EqualTo(2));
            Assert.That(B.Waves.Count, Is.EqualTo(5));
            Assert.That(B.Version, Is.EqualTo(1));
        }

        [TestCase("tennis-ball", 6)]
        [TestCase("bone-boomerang", 9)]
        [TestCase("frisbee", 10)]
        [TestCase("fish-toy", 7)]
        [TestCase("water-balloon", 9)]
        [TestCase("banana-peel", 8)]
        [TestCase("rubber-chicken", 8)]
        [TestCase("kibble-bag", 10)]
        [TestCase("mud-ball", 7)]
        [TestCase("rope-knot", 9)]
        [TestCase("bone-biscuit", 7)]
        [TestCase("treat-jar", 10)]
        public void Item_Prices(string id, int price) => Assert.That(B.Item(id).Price, Is.EqualTo(price));

        [TestCase("tennis-ball", 12f, 1.15f, 0.68f)]
        [TestCase("bone-boomerang", 12f, 2.8f, 0.68f)]
        [TestCase("frisbee", 16f, 2.4f, 0.68f)]
        [TestCase("fish-toy", 22f, 1.8f, 0.68f)]
        [TestCase("water-balloon", 7f, 3f, 0.68f)]
        [TestCase("banana-peel", 8f, 3.2f, 0.68f)]
        [TestCase("rubber-chicken", 8f, 2.6f, 0.68f)]
        [TestCase("kibble-bag", 6f, 2.2f, 0.45f)]
        [TestCase("mud-ball", 6f, 2f, 0.68f)]
        [TestCase("rope-knot", 10f, 3.4f, 0.68f)]
        public void Attack_DamageCooldownRange(string id, float dmg, float cd, float range)
        {
            var i = B.Item(id);
            Assert.That(i.Kind, Is.EqualTo(ItemKind.Attack));
            Assert.That(i.BaseDamage, Is.EqualTo(dmg).Within(1e-5f));
            Assert.That(i.Cooldown, Is.EqualTo(cd).Within(1e-5f));
            Assert.That(i.Range, Is.EqualTo(range).Within(1e-5f));
        }

        [TestCase("tennis-ball", 1, 1)]
        [TestCase("water-balloon", 1, 1)]
        [TestCase("mud-ball", 1, 1)]
        [TestCase("fish-toy", 2, 1)]
        [TestCase("rope-knot", 2, 1)]
        [TestCase("bone-biscuit", 2, 1)]
        [TestCase("rubber-chicken", 1, 2)]
        [TestCase("frisbee", 2, 2)]
        [TestCase("banana-peel", 2, 2)]
        [TestCase("kibble-bag", 2, 2)]
        [TestCase("treat-jar", 2, 2)]
        public void Item_RectFootprints(string id, int w, int h)
        {
            var fp = B.Item(id).Footprint;
            Assert.That(fp.Width, Is.EqualTo(w));
            Assert.That(fp.Height, Is.EqualTo(h));
            Assert.That(fp.Cells.Count, Is.EqualTo(w * h));
        }

        [Test]
        public void Bone_IsL3() => Assert.That(B.Item("bone-boomerang").Footprint.Cells,
            Is.EquivalentTo(Footprint.L3.Cells));

        [Test]
        public void AntiAir_OnlyFrisbeeAndKibble() =>
            Assert.That(B.Items.Where(i => i.Targets == TargetMask.GroundAndAir).Select(i => i.Id),
                Is.EquivalentTo(new[] { "frisbee", "kibble-bag" }));

        [Test]
        public void Supports_AreBiscuitAndJar()
        {
            var supports = B.Items.Where(i => i.Kind == ItemKind.Support).ToList();
            Assert.That(supports.Select(i => i.Id), Is.EquivalentTo(new[] { "bone-biscuit", "treat-jar" }));
            Assert.That(supports.All(i => i.Targets == TargetMask.None && i.Range == 0f), Is.True);
        }

        [Test]
        public void Jar_LevelStats()
        {
            var jar = B.Item("treat-jar");
            Assert.That(jar.LevelStat(StatKeys.DmgBonus, 4), Is.EqualTo(.55f).Within(1e-6f));
            Assert.That(jar.LevelStat(StatKeys.CritBonus, 2), Is.EqualTo(.08f).Within(1e-6f));
        }

        [Test]
        public void Biscuit_And_Tennis_LevelStats()
        {
            Assert.That(B.Item("bone-biscuit").LevelStat(StatKeys.CdReduction, 1), Is.EqualTo(.20f).Within(1e-6f));
            Assert.That(B.Item("tennis-ball").LevelStat(StatKeys.MaxTargets, 3), Is.EqualTo(4f));
            Assert.That(B.Item("tennis-ball").LevelStat(StatKeys.MaxBounces, 2), Is.EqualTo(2f));
            Assert.That(B.Item("kibble-bag").LevelStat(StatKeys.Pellets, 4), Is.EqualTo(8f));
        }

        [Test]
        public void Wave_Counts_8_10_12_14_16()
        {
            Assert.That(B.Waves.Select(w => w.SpawnCodes.Length), Is.EqualTo(new[] { 8, 10, 12, 14, 16 }));
            Assert.That(B.Waves.Select(w => w.Number), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void Wave_SpawnOrder_MatchesGd()
        {
            Assert.That(B.Waves.Select(w => w.SpawnCodes), Is.EqualTo(new[]
            {
                "BBRBRBRB", "BRMBMRBMRB", "BRMCQAAABMRC", "BRMTCQOFPBMTCP", "RMCAAAQTOPIRMCIK"
            }));
        }

        [Test]
        public void Wave_Codes_AllResolveToEnemy_NotBeforeFromWave()
        {
            foreach (var w in B.Waves)
                foreach (var code in w.SpawnCodes)
                    Assert.That(B.Enemy(code).FromWave, Is.LessThanOrEqualTo(w.Number), $"{code} in wave {w.Number}");
        }

        [Test]
        public void Gorilla_FixedHp1450_Leak60()
        {
            var k = B.Enemy('K');
            Assert.That(k.FixedHp, Is.EqualTo(1450));
            Assert.That(k.LeakDamage, Is.EqualTo(60));
        }

        [Test]
        public void Turtle_Armor3_Leak40_Bat_Flying()
        {
            Assert.That(B.Enemy('T').Armor, Is.EqualTo(3));
            Assert.That(B.Enemy('T').LeakDamage, Is.EqualTo(40));
            Assert.That(B.Enemies.Where(e => e.Flying).Select(e => e.Code), Is.EquivalentTo(new[] { 'A' }));
        }

        [Test]
        public void Economy_Values()
        {
            var e = B.Economy;
            Assert.That(e.StartCoins, Is.EqualTo(18));
            Assert.That(e.StartHp, Is.EqualTo(100));
            Assert.That(e.WaveRewards, Is.EqualTo(new[] { 14, 16, 18, 20 }));
            Assert.That(e.SellRatio, Is.EqualTo(0.75f));
            Assert.That(e.RerollBase, Is.EqualTo(2));
        }
    }
}
