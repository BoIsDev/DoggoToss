using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class PrepareLayoutTests
    {
        const float Eps = 0.01f;

        // Canvas sizes (reference 1080×1920, match 0.5) for: 9:16, 16:9 phone with system bars (1080×1780 px),
        // 3:4 tablet (1536×2048 px) with and without the debug panel, and a tall 9:19.5 phone.
        [TestCase(1080f, 1920f, true)]
        [TestCase(1121f, 1848f, true)]
        [TestCase(1247f, 1663f, true)]
        [TestCase(1247f, 1663f, false)]
        [TestCase(1003f, 2068f, true)]
        public void Compute_PanelsNeverOverlapBackpack(float w, float h, bool debug)
        {
            var l = LayoutMath.Compute(w, h, debug);

            if (debug) Assert.That(l.DebugY + LayoutMath.DebugHeight + LayoutMath.Gap, Is.LessThanOrEqualTo(l.DetailY + Eps));
            Assert.That(l.DetailY, Is.GreaterThanOrEqualTo(LayoutMath.HudHeight - Eps));
            Assert.That(l.DetailHeight, Is.GreaterThanOrEqualTo(LayoutMath.DetailMinHeight - Eps));
            Assert.That(l.DetailY + l.DetailHeight + LayoutMath.Gap, Is.LessThanOrEqualTo(l.BagY + Eps), "detail overlaps bag");
            Assert.That(l.StashY + l.StashCell + LayoutMath.Gap, Is.LessThanOrEqualTo(l.SuppliesY + Eps));
            Assert.That(l.SuppliesY + LayoutMath.SuppliesHeight + LayoutMath.Margin, Is.LessThanOrEqualTo(h + Eps), "supplies cut");
        }

        [Test]
        public void Compute_1080x1920_KeepsFullWidthCells()
        {
            float byWidth = LayoutMath.CellSize(1080f - 2 * LayoutMath.Margin, 4, LayoutMath.Spacing);
            Assert.That(LayoutMath.Compute(1080f, 1920f, true).Cell, Is.EqualTo(byWidth).Within(Eps));
        }
    }
}
