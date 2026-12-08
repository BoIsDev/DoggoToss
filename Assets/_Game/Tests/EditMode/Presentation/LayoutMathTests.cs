using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class LayoutMathTests
    {
        [Test]
        public void CellSize_FitsWidth()
        {
            Assert.That(LayoutMath.CellSize(1052f, 4, 8f), Is.EqualTo(257f).Within(1e-4f));
        }

        [Test]
        public void ItemRect_L3_SpansTwoCells()
        {
            var r = LayoutMath.ItemRect(Footprint.L3, new Cell(1, 2), 100f, 8f);
            Assert.That(r.x, Is.EqualTo(108f).Within(1e-4f));
            Assert.That(r.y, Is.EqualTo(216f).Within(1e-4f));
            Assert.That(r.width, Is.EqualTo(208f).Within(1e-4f));
            Assert.That(r.height, Is.EqualTo(208f).Within(1e-4f));
        }

                            }
}
