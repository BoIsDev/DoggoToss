using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class EaseTests
    {
        [Test]
        public void Endpoints()
        {
            foreach (var f in new System.Func<float, float>[] { Ease.OutBack, Ease.OutCubic, Ease.InOutSine })
            {
                Assert.That(f(0f), Is.EqualTo(0f).Within(1e-5f));
                Assert.That(f(1f), Is.EqualTo(1f).Within(1e-5f));
            }
        }

        [Test]
        public void OutBack_Overshoots()
        {
            float max = 0f;
            for (int i = 0; i <= 100; i++) max = System.Math.Max(max, Ease.OutBack(i / 100f));
            Assert.That(max, Is.GreaterThan(1.05f));
        }

        [Test]
        public void OutCubic_Monotonic()
        {
            for (int i = 1; i <= 100; i++) Assert.That(Ease.OutCubic(i / 100f), Is.GreaterThanOrEqualTo(Ease.OutCubic((i - 1) / 100f)));
        }

        [Test]
        public void Punch_StartsAndEndsAtZero_PeaksEarly()
        {
            Assert.That(Ease.Punch(0f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(Ease.Punch(1f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(Ease.Punch(0.25f), Is.GreaterThan(0.5f));
        }

        [Test]
        public void Clamp_OutOfRange()
        {
            Assert.That(Ease.OutCubic(2f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(Ease.OutCubic(-1f), Is.EqualTo(0f).Within(1e-5f));
        }
    }
}
