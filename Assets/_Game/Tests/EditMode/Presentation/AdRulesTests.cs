using System;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests
{
    /// <summary>M63: the rules behind the real ads that need no SDK.</summary>
    public class AdRulesTests
    {
        static bool Finish(AdOutcome o, out bool rewarded)
        {
            for (int i = 0; i < 100; i++) if (o.Over(0.02f, out rewarded)) return true;
            rewarded = false;
            return false;
        }

        [Test]
        public void Reward_ThenClosed_PaysAtOnce()
        {
            var o = new AdOutcome();
            o.Begin(); o.Earned();
            Assert.That(o.Over(1f, out _), Is.False, "still on screen");
            o.Closed();
            Assert.That(o.Over(0f, out bool r), Is.True);
            Assert.That(r, Is.True);
        }

        [Test]
        public void Closed_ThenLateReward_StillPays()
        {
            var o = new AdOutcome();
            o.Begin(); o.Closed();
            Assert.That(o.Over(5f, out _), Is.False, "one long frame does not end the wait");
            o.Earned();
            Assert.That(o.Over(0.02f, out bool r), Is.True);
            Assert.That(r, Is.True);
        }

        [Test]
        public void ClosedEarly_OrFailed_PaysNothing_AndTheNextAdStartsClean()
        {
            var o = new AdOutcome();
            o.Begin(); o.Closed();
            Assert.That(Finish(o, out bool r), Is.True);
            Assert.That(r, Is.False);
            o.Begin(); o.Earned(); o.Failed();
            Assert.That(o.Over(0f, out r), Is.True);
            Assert.That(r, Is.False);
            o.Begin();
            Assert.That(Finish(o, out _), Is.False);
        }

        [Test]
        public void Retry_DoublesToFiveMinutes_AndResets()
        {
            var r = new AdRetry();
            Assert.That(new[] { r.Next(), r.Next(), r.Next() }, Is.EqualTo(new[] { 2f, 4f, 8f }));
            for (int i = 0; i < 10; i++) r.Next();
            Assert.That(r.Next(), Is.EqualTo(300f));
            r.Reset();
            Assert.That(r.Next(), Is.EqualTo(2f));
        }

        [Test]
        public void LoadedAd_ExpiresWithinTheHour()
        {
            var t = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
            Assert.That(AdAge.Expired(t, t.AddMinutes(54)), Is.False);
            Assert.That(AdAge.Expired(t, t.AddMinutes(56)), Is.True);
            Assert.That(AdAge.Expired(t, t.AddMinutes(-1)), Is.True, "the clock went back");
        }
    }
}
