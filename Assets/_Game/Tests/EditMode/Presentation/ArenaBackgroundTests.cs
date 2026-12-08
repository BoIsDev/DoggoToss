using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class ArenaBackgroundTests
    {
        [Test]
        public void Cover_FillsScreen_KeepsHorizonAt35PercentOfArena()
        {
            // meadow-map 1086x1448, screen 1080x1920, arena 1060 tall.
            var r = ArenaBackground.CoverRect(1086f, 1448f, 1080f, 1920f, 1060f);
            Assert.That(r.width / r.height, Is.EqualTo(1086f / 1448f).Within(1e-4f), "no stretching");
            Assert.That(r.x, Is.LessThanOrEqualTo(0.01f));
            Assert.That(r.x + r.width, Is.GreaterThanOrEqualTo(1080f - 0.01f));
            Assert.That(r.y, Is.LessThanOrEqualTo(0.01f), "no blank top");
            Assert.That(r.y + r.height, Is.GreaterThanOrEqualTo(1920f - 0.01f), "no blank bottom");
            float horizon = r.y + r.height * ArenaBackground.SourceHorizon;
            if (r.y < -0.01f && r.y + r.height > 1920f + 0.01f)
                Assert.That(horizon, Is.EqualTo(1060f * ArenaBackground.ArenaHorizon).Within(0.5f), "horizon anchored when there is crop room");
        }

        [Test]
        public void Cover_WideScreen_StillNoBlankEdges()
        {
            var r = ArenaBackground.CoverRect(1086f, 1448f, 1600f, 1700f, 900f);
            Assert.That(r.x, Is.LessThanOrEqualTo(0.01f));
            Assert.That(r.x + r.width, Is.GreaterThanOrEqualTo(1600f - 0.01f));
            Assert.That(r.y, Is.LessThanOrEqualTo(0.01f));
            Assert.That(r.y + r.height, Is.GreaterThanOrEqualTo(1700f - 0.01f));
        }
    }
}
