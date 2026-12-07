using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class Vec2Tests
    {
        [Test]
        public void DistanceToSegment_PerpendicularAndBeyondEnd()
        {
            var a = new Vec2(-1, 0);
            var b = new Vec2(1, 0);
            Assert.That(Vec2.DistanceToSegment(new Vec2(0, 1), a, b), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(Vec2.DistanceToSegment(new Vec2(3, 0), a, b), Is.EqualTo(2f).Within(1e-5f));
            Assert.That(Vec2.DistanceToSegment(new Vec2(0, 1), a, a), Is.EqualTo(Vec2.Distance(new Vec2(0, 1), a)).Within(1e-5f));
        }

        [Test]
        public void Lerp_And_Length()
        {
            Assert.That(Vec2.Lerp(new Vec2(0, 0), new Vec2(2, 4), 0.5f).Y, Is.EqualTo(2f).Within(1e-6f));
            Assert.That(new Vec2(3, 4).Length, Is.EqualTo(5f).Within(1e-6f));
        }
    }
}
