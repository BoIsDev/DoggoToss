using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class FieldTests
    {
        [Test]
        public void EnemyPos_Start_Lane0()
        {
            var p = Field.EnemyPos(C, 0f, 0);
            Assert.That(p.X, Is.EqualTo(1.08f).Within(1e-5f));
            Assert.That(p.Y, Is.EqualTo(0.53f).Within(1e-5f));
        }

        [Test]
        public void EnemyPos_End_Converged()
        {
            var p = Field.EnemyPos(C, 1f, 2);
            Assert.That(p.X, Is.EqualTo(0.28f).Within(1e-5f));
            Assert.That(p.Y, Is.EqualTo(0.70f).Within(1e-5f));
        }

        [Test]
        public void EnemyPos_BeforeConverge_StaysInLane()
        {
            Assert.That(Field.EnemyPos(C, 0.55f, 2).Y, Is.EqualTo(0.83f).Within(1e-5f));
            Assert.That(Field.EnemyPos(C, 0.775f, 2).Y, Is.EqualTo((0.83f + 0.70f) / 2f).Within(1e-4f));
        }

        [Test]
        public void InField_Bounds()
        {
            Assert.That(Field.InField(C, new Vec2(0.5f, 0.7f)), Is.True);
            Assert.That(Field.InField(C, new Vec2(1.2f, 0.7f)), Is.False);
            Assert.That(Field.InField(C, new Vec2(0.5f, 0.4f)), Is.False);
        }
    }
}
