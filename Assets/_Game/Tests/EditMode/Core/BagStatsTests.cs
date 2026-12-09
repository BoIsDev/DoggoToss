using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    /// <summary>M7c: the backpack's power at a glance (damage per volley, throws per second, crit, anti-air).</summary>
    public class BagStatsTests
    {
        BalanceDef _b;
        RunState _run;

        [SetUp]
        public void SetUp()
        {
            _b = GdV1.Build();
            _run = new RunState(_b);
        }

        ItemInstance At(string id, int x, int y, int level = 1)
        {
            var item = _run.CreateItem(_b.Item(id), level);
            _run.Bag.Place(item, new Cell(x, y));
            return item;
        }

        [Test]
        public void EmptyBag_IsZero()
        {
            var s = BagStats.Of(_run.Bag, _b);
            Assert.That(s.Damage, Is.EqualTo(0f));
            Assert.That(s.ThrowsPerSecond, Is.EqualTo(0f));
            Assert.That(s.Crit, Is.EqualTo(0f));
            Assert.That(s.AntiAir, Is.EqualTo(0));
        }

        [Test]
        public void OneTennisBall_MatchesTheSim()
        {
            var t = _b.Item("tennis-ball");
            At("tennis-ball", 0, 0, 2);
            var s = BagStats.Of(_run.Bag, _b);
            Assert.That(s.Damage, Is.EqualTo(t.BaseDamage * BalanceDef.LevelMultiplier(2)).Within(1e-4f));
            Assert.That(s.ThrowsPerSecond, Is.EqualTo(1f / System.Math.Max(_b.Combat.ThrowMotion, t.Cooldown)).Within(1e-4f));
            Assert.That(s.Crit, Is.EqualTo(DamageCalc.CritChance(t, 2, 0f, _b.Combat.CritCap)).Within(1e-4f));
            Assert.That(s.AntiAir, Is.EqualTo(0));
        }

        [Test]
        public void Supports_RaiseTheNumbers_AndFrisbeeCountsAsAntiAir()
        {
            At("tennis-ball", 0, 0);
            var before = BagStats.Of(_run.Bag, _b);
            At("bone-biscuit", 1, 0);
            var after = BagStats.Of(_run.Bag, _b);
            Assert.That(after.ThrowsPerSecond, Is.GreaterThan(before.ThrowsPerSecond), "biscuit cuts the cooldown");
            At("treat-jar", 0, 1);
            Assert.That(BagStats.Of(_run.Bag, _b).Damage, Is.GreaterThan(after.Damage), "the jar adds damage");
            At("frisbee", 2, 2);
            Assert.That(BagStats.Of(_run.Bag, _b).AntiAir, Is.EqualTo(1));
        }

        [Test]
        public void KibbleBag_CountsEveryPellet()
        {
            var k = _b.Item("kibble-bag");
            At("kibble-bag", 0, 0);
            float pellets = k.LevelStat(StatKeys.Pellets, 1);
            Assert.That(pellets, Is.GreaterThan(1f));
            Assert.That(BagStats.Of(_run.Bag, _b).Damage, Is.EqualTo(k.BaseDamage * BalanceDef.LevelMultiplier(1) * pellets).Within(1e-3f));
        }
    }
}
