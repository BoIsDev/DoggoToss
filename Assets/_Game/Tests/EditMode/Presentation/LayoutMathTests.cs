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

        [Test]
        public void BackpackCell_LimitedByHeight_OnWideScreens()
        {
            // 1080 wide but only 1100 tall available for the whole bottom stack: height must cap the cell.
            float byWidth = LayoutMath.CellSize(1080f - 2 * LayoutMath.Margin, 4, LayoutMath.Spacing);
            float cell = LayoutMath.BackpackCell(1080f, 1100f);
            Assert.That(cell, Is.LessThan(byWidth));
            Assert.That(LayoutMath.StackHeight(cell, 1080f), Is.LessThanOrEqualTo(1100f + 1e-3f));
        }

        [Test]
        public void BackpackCell_Portrait1080x1920_UsesWidth()
        {
            float byWidth = LayoutMath.CellSize(1080f - 2 * LayoutMath.Margin, 4, LayoutMath.Spacing);
            Assert.That(LayoutMath.BackpackCell(1080f, 1920f), Is.EqualTo(byWidth).Within(1e-3f));
        }

        [Test]
        public void TouchTargets_AtLeast44()
        {
            float cell = LayoutMath.BackpackCell(720f, 1280f);
            Assert.That(LayoutMath.StashCell(720f), Is.GreaterThanOrEqualTo(44f));
            Assert.That(cell, Is.GreaterThanOrEqualTo(44f));
        }
    }
}
