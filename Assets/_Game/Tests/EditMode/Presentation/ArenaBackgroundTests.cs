using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class ArenaBackgroundTests
    {
        // M51: battle-field.png is 1125x2000; its grass edge goes on the battle's ground line.
        [TestCase(1080f, 1920f, 1030f)]
        [TestCase(1536f, 2048f, 1100f)]
        [TestCase(1080f, 2400f, 1350f)]
        [TestCase(1600f, 1700f, 900f)]
        public void Cover_NoStretch_FullWidth_NoBlankTop_GrassEdgeOnTheGround(float w, float h, float ground)
        {
            var r = ArenaBackground.CoverRect(1125f, 2000f, w, h, ground);
            Assert.That(r.width / r.height, Is.EqualTo(1125f / 2000f).Within(1e-4f), "no stretching");
            Assert.That(r.x, Is.LessThanOrEqualTo(0.01f));
            Assert.That(r.x + r.width, Is.GreaterThanOrEqualTo(w - 0.01f));
            Assert.That(r.y, Is.LessThanOrEqualTo(0.01f), "no blank top");
            Assert.That(r.y + r.height * ArenaBackground.SourceGround, Is.EqualTo(ground).Within(0.5f), "the grass edge on the ground line");
        }
    }
}
