using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Pure layout numbers for the Prepare screen, in canvas units (reference 1080×1920), y measured downward.
    /// Bottom stack (top→bottom): backpack 4×4, stash row of 5, Supplies bar.
    /// </summary>
    public static class LayoutMath
    {
        public const float Margin = 14f;
        public const float Spacing = 8f;
        public const float Gap = 16f;
        public const float SuppliesHeight = 140f;
        public const float HudHeight = 110f;
        public const float DebugHeight = 2 * 56f + 6f;
        public const float DetailMinHeight = 120f;
        public const float PreviewHeight = 44f;
        public const float SummaryHeight = 40f;
        public const float ThreatHeight = 40f;
        public const float ShopCardMax = 180f;
        /// <summary>Share of the bottom row taken by the Battle button (rest is Supplies).</summary>
        public const float BattleShare = 0.36f;

        public static float CellSize(float availableWidth, int columns, float spacing) =>
            (availableWidth - spacing * (columns - 1)) / columns;

        public static float GridSize(int count, float cell, float spacing) => count * cell + (count - 1) * spacing;

        /// <summary>Bounding rect of a footprint placed at anchor, relative to the grid's top-left corner.</summary>
        public static Rect ItemRect(Footprint fp, Cell anchor, float cell, float spacing) =>
            new Rect(anchor.X * (cell + spacing), anchor.Y * (cell + spacing),
                GridSize(fp.Width, cell, spacing), GridSize(fp.Height, cell, spacing));

        public static float StashCell(float width) => CellSize(width - 2 * Margin, Stash.Capacity, Spacing);

        /// <summary>Height of the whole bottom stack for a given backpack cell size.</summary>
        public static float StackHeight(float backpackCell, float width) =>
            GridSize(BackpackGrid.Height, backpackCell, Spacing) + Gap
            + Mathf.Min(StashCell(width), backpackCell) + Gap + SuppliesHeight + Margin;

        /// <summary>Largest backpack cell that fits the width and keeps the bottom stack within availableHeight.</summary>
        public static float BackpackCell(float width, float availableHeight)
        {
            float byWidth = CellSize(width - 2 * Margin, BackpackGrid.Width, Spacing);
            float fixedPart = Gap + StashCell(width) + Gap + SuppliesHeight + Margin + Spacing * (BackpackGrid.Height - 1);
            float byHeight = (availableHeight - fixedPart) / BackpackGrid.Height;
            return Mathf.Max(44f, Mathf.Min(byWidth, byHeight));
        }
    
        /// <summary>
        /// Full Prepare layout. The field area between HUD and backpack always keeps room for the debug panel
        /// (dev builds) and a detail panel of at least DetailMinHeight, so neither ever covers the backpack.
        /// </summary>
        public static PrepareLayout Compute(float width, float height, bool debug)
        {
            // Debug panel and item detail open *over* the shop row, so only the shop row is reserved (M3b).
            float shopCard = Mathf.Min((width - 2 * Margin - 3 * Spacing) / 4f, ShopCardMax);
            float fieldMin = SummaryHeight + Gap + Mathf.Max(shopCard, DetailMinHeight) + Gap + PreviewHeight + ThreatHeight + Gap;
            float cell = BackpackCell(width, height - HudHeight - fieldMin);
            float stashCell = Mathf.Min(StashCell(width), cell);
            float bagSize = GridSize(BackpackGrid.Width, cell, Spacing);
            float stashWidth = GridSize(Stash.Capacity, stashCell, Spacing);

            var l = new PrepareLayout
            {
                Cell = cell,
                StashCell = stashCell,
                SuppliesY = height - Margin - SuppliesHeight,
                BagX = (width - bagSize) / 2f,
                StashX = (width - stashWidth) / 2f,
                SummaryY = HudHeight,
                ShopCardSize = shopCard,
            };
            l.ShopY = l.SummaryY + SummaryHeight + Gap;
            l.DebugY = l.ShopY;
            l.StashY = l.SuppliesY - Gap - stashCell;
            l.BagY = l.StashY - Gap - bagSize;
            l.ThreatY = l.BagY - Gap - ThreatHeight;
            l.PreviewY = l.ThreatY - PreviewHeight;
            l.DetailY = l.ShopY;
            l.DetailHeight = l.BagY - Gap - l.DetailY;

            float row = width - 2 * Margin;
            l.BattleW = row * BattleShare;
            l.SuppliesX = Margin;
            l.SuppliesW = row - l.BattleW - Gap;
            l.BattleX = Margin + l.SuppliesW + Gap;

            // Prepare keeps a thin field strip; in Battle stash/Supplies hide, the bag drops to the bottom and the
            // field takes everything between HUD and bag (GD 2).
            l.FieldY = HudHeight;
            l.FieldHeight = l.BagY - Gap - HudHeight;
            l.BattleBagY = height - Margin - bagSize;
            l.BattleFieldHeight = l.BattleBagY - Gap - HudHeight;
            return l;
        }
    }

    /// <summary>Positions (top-left, y down) and sizes of the Prepare screen blocks, in canvas units.</summary>
    public struct PrepareLayout
    {
        public float Cell, StashCell;
        public float BagX, BagY, StashX, StashY, SuppliesY;
        public float DebugY, DetailY, DetailHeight, PreviewY;
        public float SummaryY, ShopY, ShopCardSize, ThreatY;
        public float SuppliesX, SuppliesW, BattleX, BattleW;
        public float FieldY, FieldHeight, BattleBagY, BattleFieldHeight;
    }
}
