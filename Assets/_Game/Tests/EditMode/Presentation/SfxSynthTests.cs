using System;
using System.Linq;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class SfxSynthTests
    {
        const int Rate = 44100;
        static readonly Sfx[] All = (Sfx[])Enum.GetValues(typeof(Sfx));

        [Test]
        public void Length_MatchesDuration()
        {
            foreach (var s in All)
                Assert.That(SfxSynth.Samples(s, Rate).Length, Is.EqualTo((int)Math.Round(SfxSynth.Duration(s) * Rate)), s.ToString());
        }

        [Test]
        public void NeverClips_AndNotSilent()
        {
            foreach (var s in All)
            {
                var x = SfxSynth.Samples(s, Rate);
                Assert.That(x.Max(Math.Abs), Is.LessThanOrEqualTo(1f), s.ToString());
                Assert.That(x.Max(Math.Abs), Is.GreaterThan(0.05f), s + " is audible");
            }
        }

        [Test]
        public void SoundsAreDistinct()
        {
            var sigs = All.Select(s => SfxSynth.Samples(s, Rate).Take(4000)
                .Select((v, i) => (long)(i + 1) * (long)Math.Round(v * 1000)).Sum()).ToList();
            Assert.That(sigs, Is.Unique);
        }

        [Test]
        public void Ends_Quiet_NoClick()
        {
            foreach (var s in All)
            {
                var x = SfxSynth.Samples(s, Rate);
                Assert.That(Math.Abs(x[x.Length - 1]), Is.LessThan(0.02f), s.ToString());
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Music_LoopsSeamlessly(bool battle)
        {
            var m = SfxSynth.Music(battle, 22050);
            Assert.That(m.Length / 22050f, Is.InRange(4f, 12f));
            Assert.That(Math.Abs(m[0]), Is.LessThan(0.02f));
            Assert.That(Math.Abs(m[m.Length - 1]), Is.LessThan(0.02f));
            Assert.That(m.Max(Math.Abs), Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void Deterministic() =>
            Assert.That(SfxSynth.Samples(Sfx.Hit, Rate), Is.EqualTo(SfxSynth.Samples(Sfx.Hit, Rate)));
    }
}
