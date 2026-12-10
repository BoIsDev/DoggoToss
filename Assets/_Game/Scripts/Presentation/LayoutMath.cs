using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Pure layout numbers for the Prepare screen, in canvas units (reference 1080×1920), y measured downward.
    /// Bottom stack (top→bottom): stats row, backpack 4×4, stash row of 5, Supplies bar, Battle — above a banner-ad band.
    /// </summary>
    public static class LayoutMath
    {
        public const float Margin = 24f;
        public const float Spacing = 8f;
        public const float Gap = 16f;
        /// <summary>Inner padding of the painted panels (backpack, stash, supplies) around their cells.</summary>
        public const float PanelPad = 22f;
        /// <summary>Thickness of the Supplies panel's painted rim.</summary>
        public const float SuppliesFrame = 28f;
        /// <summary>Height of the plaque label ("BACKPACK") centred on a panel's top edge.</summary>
        public const float LabelHeight = 52f;
        /// <summary>The arena runs this far under the combat backpack frame (demo: +20).</summary>
        public const float ArenaOverlap = 20f;
        /// <summary>Stash panel tucks this far under the backpack panel (demo: 8 px overlap).</summary>
        public const float StashOverlap = 10f;
        public const float HudHeight = 130f;
        public const float DebugHeight = 2 * 56f + 6f;
        public const float DetailMinHeight = 240f;
        public const float SummaryHeight = 40f;
        /// <summary>M10: the wave preview panel (plaque over a framed row of enemy slots).</summary>
        public const float PreviewHeight = 214f;
        /// <summary>M32: the "New: …" line wraps to two lines inside the info card.</summary>
        public const float ThreatHeight = 64f;
        /// <summary>M11: the row under the HUD where the wave preview's badge waits (the big preview overlays below it).</summary>
        public const float BadgeHeight = 76f;
        /// <summary>M7c: the bag's power row (damage, speed, crit, anti-air) right above the backpack panel.</summary>
        public const float StatsHeight = 80f;
        /// <summary>Air between the stats row and the backpack's top label.</summary>
        public const float StatsGap = 6f;

        /// <summary>M7c: bottom band kept free for a banner ad (~7% of the height, 110–160 units).</summary>
        public static float AdBand(float height) => Mathf.Round(Mathf.Clamp(height * 0.07f, 110f, 160f));

        public static float CellSize(float availableWidth, int columns, float spacing) =>
            (availableWidth - spacing * (columns - 1)) / columns;

        public static float GridSize(int count, float cell, float spacing) => count * cell + (count - 1) * spacing;

        /// <summary>Bounding rect of a footprint placed at anchor, relative to the grid's top-left corner.</summary>
        public static Rect ItemRect(Footprint fp, Cell anchor, float cell, float spacing) =>
            new Rect(anchor.X * (cell + spacing), anchor.Y * (cell + spacing),
                GridSize(fp.Width, cell, spacing), GridSize(fp.Height, cell, spacing));

        /// <summary>A 9:16 column width: supplies/battle heights follow it so tablets don't get huge bars.</summary>
        static float Unit(float w, float h) => Mathf.Min(w, h * 0.5625f);

        /// <summary>
        /// Demo geometry (gameplay-layout.mjs, M4d). Combat: the backpack panel sits at the bottom and the arena runs
        /// from the top of the screen to just under its frame. Prepare: the dock (backpack, attached stash, Supplies
        /// shop, Battle) rises to the bottom of the screen; the strip left under the HUD holds the wave info and the
        /// item detail panel. Cells are capped at the demo's 5-column scale so the 4×4 bag keeps the demo's proportions.
        /// </summary>
        public static PrepareLayout Compute(float width, float height, bool debug)
        {
            float u = Unit(width, height);
            float suppliesH = Mathf.Round(0.22f * u), battleH = Mathf.Round(0.15f * u);
            float pad = PanelPad, sp = Spacing, half = LabelHeight / 2f;
            float ad = AdBand(height), bottom = height - ad; // everything sits above the ad band
            float stats = StatsHeight + StatsGap;

            // Dock height is linear in the cell size s: evaluate at s = 0 and s = 1.
            float Dock(float s)
            {
                float bagPanel = half + 2 * pad + GridSize(4, s, sp);
                float stashCell = (GridSize(4, s, sp) - 4 * sp) / 5f;
                float stashPanel = half + 2 * pad + stashCell;
                return stats + bagPanel + stashPanel - StashOverlap + Gap + suppliesH + Gap + battleH;
            }
            float d0 = Dock(0f), slope = Dock(1f) - d0;
            float byWidth = CellSize(width - 2 * Margin - 2 * pad, 5, sp);
            float byHeight = (bottom - Margin - HudHeight - DetailMinHeight - Gap - d0) / slope;
            float cell = Mathf.Max(44f, Mathf.Min(byWidth, byHeight));

            float grid = GridSize(4, cell, sp);
            float stash = (grid - 4 * sp) / 5f;
            float panelW = grid + 2 * pad;
            float dockTop = bottom - Margin - Dock(cell);

            var l = new PrepareLayout { Cell = cell, StashCell = stash, AdY = bottom, AdH = ad };
            l.BagX = (width - grid) / 2f;
            l.StatsY = dockTop;
            l.BagY = dockTop + stats + half + pad;
            l.StashX = l.BagX;
            float stashPanelY = l.BagY + grid + pad - StashOverlap;
            l.StashY = stashPanelY + half + pad;
            l.SuppliesX = (width - panelW) / 2f;
            l.SuppliesW = panelW;
            l.SuppliesH = suppliesH;
            l.SuppliesY = l.StashY + stash + pad + Gap;
            l.BattleW = Mathf.Max(200f, panelW * 0.72f);
            l.BattleX = (width - l.BattleW) / 2f;
            l.BattleY = l.SuppliesY + suppliesH + Gap;
            l.BattleH = battleH;

            // Shop inside Supplies: three offers + a near-square Reroll on the right, under the panel's label.
            // The price chips stand clear of the panel's painted bottom rim (pad * 0.6 left them on it).
            float innerTop = l.SuppliesY + half + 6f, innerH = suppliesH - half - 6f - (SuppliesFrame + 6f);
            l.ShopCardSize = innerH;
            l.ShopX = l.SuppliesX + pad;
            l.ShopY = innerTop;
            l.ShopW = panelW - 2 * pad;

            // Info strip between HUD and dock (prepare only).
            // M32 (review): one card under the HUD — the WAVE n badge with the summary to its right, the "New: …" line under them.
            l.PreviewY = HudHeight + 44f; // under the HUD's DEV / speed chips
            l.SummaryY = l.PreviewY + (BadgeHeight - SummaryHeight) / 2f;
            l.ThreatY = l.PreviewY + BadgeHeight + 2f;
            l.DetailY = HudHeight;
            l.DetailHeight = dockTop - Gap - HudHeight;
            l.DebugY = HudHeight;

            // Combat: bag panel at the bottom; arena from the top to just under its frame.
            l.BattleBagY = bottom - Margin - pad - grid;
            l.BattleStatsY = l.BattleBagY - pad - half - stats;
            l.ArenaHeight = l.BattleBagY - pad + ArenaOverlap;
            return l;
        }
    }

    /// <summary>Positions (top-left, y down) and sizes of the screen blocks, in canvas units.</summary>
    public struct PrepareLayout
    {
        public float Cell, StashCell;
        /// <summary>Backpack grid top-left while preparing (BagY) and in combat (BattleBagY).</summary>
        public float BagX, BagY, BattleBagY;
        public float StashX, StashY;
        public float SuppliesX, SuppliesY, SuppliesW, SuppliesH;
        public float ShopX, ShopY, ShopW, ShopCardSize;
        public float BattleX, BattleY, BattleW, BattleH;
        public float SummaryY, PreviewY, ThreatY, DetailY, DetailHeight, DebugY;
        public float ArenaHeight;
        /// <summary>Top of the bag's stats row while preparing / in combat (always the same distance above the grid).</summary>
        public float StatsY, BattleStatsY;
        /// <summary>Banner-ad band at the bottom (kept free).</summary>
        public float AdY, AdH;
    }
}
