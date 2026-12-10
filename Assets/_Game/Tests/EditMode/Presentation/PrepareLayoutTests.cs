using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>Demo geometry (M4d): fixed arena on top, dock (Backpack, Stash, Supplies-shop, Battle) at the bottom.</summary>
    public class PrepareLayoutTests
    {
        const float Eps = 0.01f;

        // Canvas sizes (reference 1080×1920, match 0.5): 9:16, 16:9 phone with system bars, 3:4 tablet, tall 9:19.5,
        // 9:21 and a short window.
        [TestCase(1080f, 1920f, true)]
        [TestCase(1121f, 1848f, true)]
        [TestCase(1247f, 1663f, true)]
        [TestCase(1247f, 1663f, false)]
        [TestCase(1003f, 2068f, true)]
        [TestCase(960f, 2240f, true)]
        [TestCase(1200f, 1500f, true)]
        public void Compute_DockFitsAndNeverOverlaps(float w, float h, bool debug)
        {
            var l = LayoutMath.Compute(w, h, debug);
            float m = LayoutMath.Margin, pad = LayoutMath.PanelPad, label = LayoutMath.LabelHeight;
            float grid = LayoutMath.GridSize(4, l.Cell, LayoutMath.Spacing);
            float stashGrid = LayoutMath.GridSize(5, l.StashCell, LayoutMath.Spacing);

            Assert.That(l.Cell, Is.GreaterThanOrEqualTo(44f), "bag cells are touch targets");
            Assert.That(l.StashCell, Is.GreaterThanOrEqualTo(44f), "stash slots are touch targets");
            Assert.That(l.BagX - pad, Is.GreaterThanOrEqualTo(m - Eps), "bag panel inside the screen");
            Assert.That(l.BagX + grid + pad, Is.LessThanOrEqualTo(w - m + Eps));
            Assert.That(l.StashX, Is.GreaterThanOrEqualTo(l.BagX - Eps), "stash as wide as the bag at most");
            Assert.That(l.StashX + stashGrid, Is.LessThanOrEqualTo(l.BagX + grid + Eps));

            // Prepare: info strip ▸ backpack ▸ stash ▸ supplies ▸ battle, all on screen.
            float bagTop = l.BagY - pad - label / 2f;
            Assert.That(l.DetailY, Is.GreaterThanOrEqualTo(LayoutMath.HudHeight - Eps), "info strip under the HUD");
            Assert.That(l.DetailY + l.DetailHeight + LayoutMath.Gap, Is.LessThanOrEqualTo(bagTop + Eps), "detail never covers the bag");
            Assert.That(l.DetailHeight, Is.GreaterThanOrEqualTo(LayoutMath.DetailMinHeight - Eps));
            Assert.That(l.ThreatY + LayoutMath.ThreatHeight, Is.LessThanOrEqualTo(l.DetailY + l.DetailHeight + Eps), "strip lines fit");
            Assert.That(l.SummaryY + LayoutMath.SummaryHeight, Is.LessThanOrEqualTo(l.PreviewY + LayoutMath.BadgeHeight + Eps), "M32: summary on the badge's row");
            Assert.That(l.PreviewY + LayoutMath.BadgeHeight, Is.LessThanOrEqualTo(l.ThreatY + Eps), "badge row above the threat line");
            Assert.That(l.StashY - pad - label / 2f, Is.GreaterThanOrEqualTo(l.BagY + grid - Eps), "stash panel below the bag grid");
            Assert.That(l.SuppliesY, Is.GreaterThanOrEqualTo(l.StashY + l.StashCell + pad - Eps), "supplies below stash");
            Assert.That(l.BattleY, Is.GreaterThanOrEqualTo(l.SuppliesY + l.SuppliesH - Eps), "battle below supplies");
            Assert.That(l.BattleY + l.BattleH, Is.LessThanOrEqualTo(l.AdY - m + Eps), "battle button above the ad band");
            // M7c: a banner-ad band stays free at the bottom; the bag's stats row sits right above its panel.
            Assert.That(l.AdH, Is.InRange(110f, 160f));
            Assert.That(l.AdY + l.AdH, Is.EqualTo(h).Within(Eps));
            Assert.That(l.StatsY + LayoutMath.StatsHeight, Is.LessThanOrEqualTo(bagTop + Eps), "stats above the bag panel");
            Assert.That(l.StatsY, Is.GreaterThanOrEqualTo(l.DetailY + l.DetailHeight - Eps), "stats below the info strip");
            Assert.That(l.BattleW, Is.GreaterThanOrEqualTo(200f), "Battle is a big touch target");

            // Shop lives inside Supplies.
            Assert.That(l.ShopX, Is.GreaterThanOrEqualTo(l.SuppliesX - Eps));
            Assert.That(l.ShopX + l.ShopW, Is.LessThanOrEqualTo(l.SuppliesX + l.SuppliesW + Eps));
            Assert.That(l.ShopY, Is.GreaterThanOrEqualTo(l.SuppliesY - Eps));
            Assert.That(l.ShopY + l.ShopCardSize, Is.LessThanOrEqualTo(l.SuppliesY + l.SuppliesH - LayoutMath.SuppliesFrame + Eps),
                "price chips clear the panel's painted rim");
            Assert.That(l.ShopCardSize, Is.GreaterThanOrEqualTo(44f));
        }

        [TestCase(1080f, 1920f)]
        [TestCase(1247f, 1663f)]
        [TestCase(1003f, 2068f)]
        public void Compute_Battle_BagAtBottom_ArenaToItsTop(float w, float h)
        {
            var l = LayoutMath.Compute(w, h, true);
            float grid = LayoutMath.GridSize(4, l.Cell, LayoutMath.Spacing);
            Assert.That(l.BattleBagY + grid + LayoutMath.PanelPad + LayoutMath.Margin, Is.EqualTo(l.AdY).Within(Eps), "bag panel just above the ad band");
            Assert.That(l.BattleStatsY + LayoutMath.StatsHeight, Is.LessThanOrEqualTo(l.BattleBagY - LayoutMath.PanelPad - LayoutMath.LabelHeight / 2f + Eps), "stats above the combat bag");
            float frameTop = l.BattleBagY - LayoutMath.PanelPad;
            Assert.That(l.ArenaHeight, Is.EqualTo(frameTop + LayoutMath.ArenaOverlap).Within(Eps), "arena runs to the bag (demo +20)");
            Assert.That(l.BagY, Is.LessThan(l.BattleBagY), "prepare lifts the bag");
        }

        [Test]
        public void Compute_1080x1920_CellNearTheDemoFiveColumnScale()
        {
            float cap = LayoutMath.CellSize(1080f - 2 * LayoutMath.Margin - 2 * LayoutMath.PanelPad, 5, LayoutMath.Spacing);
            // M7c/M10: the ad band, the bigger stats row and the framed wave preview take height, so a 9:16 screen is
            // height-bound (≈72% of the demo's five-column cap, 139 units on 1080×1920).
            Assert.That(LayoutMath.Compute(1080f, 1920f, true).Cell, Is.InRange(cap * 0.70f, cap + Eps));
        }
    }
}
