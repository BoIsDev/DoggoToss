using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class FootprintTests
    {
        [Test]
        public void Footprint_Rect2x1_HasTwoCellsWide()
        {
            var fp = Footprint.Rect(2, 1);
            Assert.That(fp.Cells, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0) }));
            Assert.That(fp.Width, Is.EqualTo(2));
            Assert.That(fp.Height, Is.EqualTo(1));
        }

        [Test]
        public void Footprint_L3_Cells()
        {
            var fp = Footprint.L3;
            Assert.That(fp.Cells, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1) }));
            Assert.That(fp.Cells, Has.No.Member(new Cell(1, 1)));
            Assert.That(fp.Width, Is.EqualTo(2));
            Assert.That(fp.Height, Is.EqualTo(2));
        }

        [Test]
        public void Cell_Addition()
        {
            Assert.That(new Cell(1, 2) + new Cell(3, -1), Is.EqualTo(new Cell(4, 1)));
        }
    }
}
