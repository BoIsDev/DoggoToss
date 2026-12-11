using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>M35 (step 5): the pure curves behind press, reward reveal and haptics.</summary>
    public class FeelCurveTests
    {
        [Test]
        public void Press_DipsFast_SpringsBackPastOne_EndsAtOne()
        {
            Assert.That(PressFeel.ScaleAt(true, 0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(PressFeel.ScaleAt(true, PressFeel.DownTime), Is.EqualTo(PressFeel.Pressed).Within(1e-4f));
            Assert.That(PressFeel.ScaleAt(true, 5f), Is.EqualTo(PressFeel.Pressed).Within(1e-4f), "held: stays down");
            Assert.That(PressFeel.ScaleAt(false, 0f), Is.EqualTo(PressFeel.Pressed).Within(1e-4f));
            float peak = 0f;
            for (float t = 0f; t <= PressFeel.UpTime; t += 0.005f) peak = UnityEngine.Mathf.Max(peak, PressFeel.ScaleAt(false, t));
            Assert.That(peak, Is.GreaterThan(1.005f), "a little overshoot: it springs");
            Assert.That(PressFeel.ScaleAt(false, PressFeel.UpTime), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(PressFeel.Pressed, Is.InRange(0.88f, 0.95f));
        }

        [Test]
        public void Stars_PopInTurn_OneAfterAnother()
        {
            for (int i = 0; i < 3; i++)
            {
                float start = RewardReveal.StarStart(i);
                Assert.That(RewardReveal.StarScale(i, start - 0.01f), Is.EqualTo(0f), $"star {i} waits");
                Assert.That(RewardReveal.StarScale(i, start + RewardReveal.StarPop), Is.EqualTo(1f).Within(1e-4f), $"star {i} lands");
                if (i > 0) Assert.That(start, Is.GreaterThan(RewardReveal.StarStart(i - 1) + 0.2f), "a beat between stars");
            }
            float peak = 0f;
            for (float t = 0f; t < 2f; t += 0.01f) peak = UnityEngine.Mathf.Max(peak, RewardReveal.StarScale(0, t));
            Assert.That(peak, Is.GreaterThan(1.05f), "it pops past its size");
        }

        [Test]
        public void Rewards_CountUpFromZero_ToTheExactValue()
        {
            Assert.That(RewardReveal.CountUp(12, 0f), Is.EqualTo(0));
            int mid = RewardReveal.CountUp(12, (RewardReveal.CountFrom + RewardReveal.CountTo) / 2f);
            Assert.That(mid, Is.InRange(1, 11));
            Assert.That(RewardReveal.CountUp(12, RewardReveal.CountTo), Is.EqualTo(12));
            Assert.That(RewardReveal.CountUp(12, 9f), Is.EqualTo(12));
            Assert.That(RewardReveal.CountUp(0, 0.5f), Is.EqualTo(0));
            int last = 0;
            for (float t = 0f; t < 2f; t += 0.02f) { int v = RewardReveal.CountUp(57, t); Assert.That(v, Is.GreaterThanOrEqualTo(last)); last = v; }
            Assert.That(RewardReveal.Done(RewardReveal.Duration(3), 3), Is.True);
            Assert.That(RewardReveal.Done(RewardReveal.StarStart(2), 3), Is.False);
            Assert.That(RewardReveal.Duration(0), Is.LessThan(RewardReveal.Duration(3)));
        }

        [Test]
        public void Haptics_OffWhenDisabled_LightIsThrottled()
        {
            Haptics.Reset();
            Haptics.Enabled = false;
            Assert.That(Haptics.Pulse(HapticKind.Heavy, 0f), Is.False);
            Assert.That(Haptics.Count, Is.EqualTo(0));
            Haptics.Enabled = true;
            Assert.That(Haptics.Pulse(HapticKind.Light, 1f), Is.True);
            Assert.That(Haptics.Pulse(HapticKind.Light, 1.05f), Is.False, "crits in a row do not buzz non-stop");
            Assert.That(Haptics.Pulse(HapticKind.Medium, 1.02f), Is.True, "a stronger buzz is never swallowed by a weaker one");
            Assert.That(Haptics.Pulse(HapticKind.Medium, 1.04f), Is.False, "nothing as strong closer than the minimum gap");
            Assert.That(Haptics.Pulse(HapticKind.Heavy, 1.05f), Is.True, "the wave's last kill right after a crit still lands");
            Assert.That(Haptics.Pulse(HapticKind.Light, 1.3f), Is.True);
            Assert.That(Haptics.Count, Is.EqualTo(4));
            Assert.That(Haptics.Last, Is.EqualTo(HapticKind.Light));
            Haptics.Reset();
        }
    }
}
