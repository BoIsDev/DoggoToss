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

            Assert.That(l.SummaryY, Is.GreaterThanOrEqualTo(LayoutMath.HudHeight - Eps));
            Assert.That(l.SummaryY + LayoutMath.SummaryHeight, Is.LessThanOrEqualTo(l.ShopY + Eps), "summary overlaps shop");
            Assert.That(l.ShopCardSize, Is.GreaterThanOrEqualTo(44f), "shop cards are touch targets");
            Assert.That(l.ShopY + l.ShopCardSize + LayoutMath.Gap, Is.LessThanOrEqualTo(l.PreviewY + Eps), "shop overlaps preview");
            Assert.That(l.PreviewY + LayoutMath.PreviewHeight, Is.LessThanOrEqualTo(l.ThreatY + Eps));
            Assert.That(l.ThreatY + LayoutMath.ThreatHeight + LayoutMath.Gap, Is.LessThanOrEqualTo(l.BagY + Eps), "threat line overlaps bag");
            Assert.That(l.DetailY, Is.EqualTo(l.ShopY).Within(Eps), "detail panel opens over the shop row");
            Assert.That(l.DetailY + l.DetailHeight + LayoutMath.Gap, Is.LessThanOrEqualTo(l.BagY + Eps), "detail overlaps bag");
            Assert.That(l.DetailHeight, Is.GreaterThanOrEqualTo(LayoutMath.DetailMinHeight - Eps));
            Assert.That(l.StashY + l.StashCell + LayoutMath.Gap, Is.LessThanOrEqualTo(l.SuppliesY + Eps));
            Assert.That(l.SuppliesY + LayoutMath.SuppliesHeight + LayoutMath.Margin, Is.LessThanOrEqualTo(h + Eps), "supplies cut");
            Assert.That(l.SuppliesX + l.SuppliesW + LayoutMath.Gap, Is.LessThanOrEqualTo(l.BattleX + Eps), "supplies overlaps Battle");
            Assert.That(l.BattleX + l.BattleW, Is.LessThanOrEqualTo(w - LayoutMath.Margin + Eps));
            Assert.That(l.BattleW, Is.GreaterThanOrEqualTo(200f), "Battle button is a big touch target");
        }

        [TestCase(1080f, 1920f)]
        [TestCase(1247f, 1663f)]
        [TestCase(1003f, 2068f)]
        public void Compute_Battle_BagAtBottom_FieldExpands(float w, float h)
        {
            var l = LayoutMath.Compute(w, h, true);
            float bag = LayoutMath.GridSize(4, l.Cell, LayoutMath.Spacing);
            Assert.That(l.BattleBagY + bag + LayoutMath.Margin, Is.EqualTo(h).Within(Eps), "bag sits at the bottom");
            Assert.That(l.BattleFieldHeight, Is.EqualTo(l.BattleBagY - LayoutMath.Gap - LayoutMath.HudHeight).Within(Eps));
            Assert.That(l.BattleFieldHeight, Is.GreaterThan(l.FieldHeight), "field grows when stash/supplies hide");
        }

        [Test]
        public void Compute_1080x1920_KeepsFullWidthCells()
        {
            float byWidth = LayoutMath.CellSize(1080f - 2 * LayoutMath.Margin, 4, LayoutMath.Spacing);
            Assert.That(LayoutMath.Compute(1080f, 1920f, true).Cell, Is.EqualTo(byWidth).Within(Eps));
        }
    }
}
