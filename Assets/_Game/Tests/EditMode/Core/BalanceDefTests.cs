using System.Collections.Generic;
using DoggoToss.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace DoggoToss.Tests.Core
{
    public class BalanceDefTests
    {
        [TestCase(1, 1f)]
        [TestCase(2, 1.6f)]
        [TestCase(3, 2.2f)]
        [TestCase(4, 2.8f)]
        public void LevelMultiplier(int level, float expected)
        {
            Assert.That(BalanceDef.LevelMultiplier(level), Is.EqualTo(expected).Within(1e-4f));
        }

        [TestCase(1, 100)]
        [TestCase(2, 155)]
        [TestCase(3, 210)]
        [TestCase(4, 265)]
        [TestCase(5, 320)]
        public void WaveHp(int wave, int expected)
        {
            Assert.That(BalanceDef.WaveHp(wave), Is.EqualTo(expected));
        }

        [Test]
        public void LevelStat_Level3_ReadsIndex2_MissingKeyIsZero()
        {
            var item = new ItemDef("bone-biscuit", "Bone Biscuit", ItemKind.Support, Footprint.Rect(2, 1), 7,
                0f, 0f, 0f, TargetMask.None,
                new Dictionary<string, float[]> { { StatKeys.CdReduction, new[] { .20f, .25f, .30f, .35f } } });
            Assert.That(item.LevelStat(StatKeys.CdReduction, 3), Is.EqualTo(.30f).Within(1e-6f));
            Assert.That(item.LevelStat(StatKeys.DmgBonus, 3), Is.EqualTo(0f));
        }
    
        [Test]
        public void Lookups_ById_AllocateNothing_AndStillFindEverything()
        {
            // Called mid-battle on every leak and every summon/split (prompt §11: 0 B GC per frame).
            var b = GdV1.Build();
            foreach (var e in b.Enemies) Assert.That(b.Enemy(e.Code), Is.SameAs(e));
            foreach (var i in b.Items) Assert.That(b.Item(i.Id), Is.SameAs(i));
            NUnit.Framework.TestDelegate enemy = () => { b.Enemy('K'); }, item = () => { b.Item("frisbee"); };
            enemy(); item();
            Assert.That(enemy, Is.Not.AllocatingGCMemory());
            Assert.That(item, Is.Not.AllocatingGCMemory());
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => b.Enemy('?'));
        }
    }
}
