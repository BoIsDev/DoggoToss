using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class WavePreviewTests
    {
        [Test]
        public void Kinds_KeepBossWhenTrimmed_AndCountTheRest()
        {
            // Eleven kinds (B R M C A Q T O P I K) with the boss last.
            var p = WavePreview.Kinds("BBRRMMCCAQTOPIIK", 6, c => c == 'K');
            Assert.That(p.Codes, Does.Contain('K'), "the boss is always shown");
            Assert.That(p.Codes.Length, Is.EqualTo(6));
            Assert.That(p.Hidden, Is.EqualTo(5), "+5 more kinds");
            Assert.That(p.Counts[System.Array.IndexOf(p.Codes, 'B')], Is.EqualTo(2));
        }

        [Test]
        public void Kinds_FitWithoutTrimming()
        {
            var p = WavePreview.Kinds("BBBBBRRR", 6, c => false);
            Assert.That(p.Codes, Is.EqualTo(new[] { 'B', 'R' }));
            Assert.That(p.Hidden, Is.EqualTo(0));
        }

        [TestCase(1080f)]
        [TestCase(960f)]
        public void MaxIcons_FitTheWidth(float width)
        {
            int n = WavePreview.MaxIcons(width, 200f, 56f, 56f);
            float right = LayoutMath.Margin + 200f + n * (56f + 56f) + 70f; // + room for "+k"
            Assert.That(right, Is.LessThanOrEqualTo(width - LayoutMath.Margin + 0.01f));
            Assert.That(n, Is.GreaterThanOrEqualTo(5));
        }
    }
}
