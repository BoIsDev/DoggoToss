using System.Linq;
using DoggoToss.Core;

namespace DoggoToss.Presentation
{
    /// <summary>Pure drag geometry and drop-target priority (Supplies > stash slot > backpack).</summary>
    public static class DragMath
    {
        /// <summary>Footprint anchor when the grabbed cell is over pointerCell.</summary>
        public static Cell AnchorFromPointer(Cell pointerCell, Cell grabOffset) => pointerCell - grabOffset;

        /// <summary>Which footprint cell the finger grabbed; the L gap or a miss falls back to the first cell.</summary>
        public static Cell GrabOffset(Footprint fp, Cell anchor, Cell pointerCell)
        {
            var offset = pointerCell - anchor;
            return fp.Cells.Contains(offset) ? offset : fp.Cells[0];
        }

        /// <param name="hotSlot">Stash slot under the floating piece, -1 if none.</param>
        /// <param name="fingerSlot">Stash slot under the finger, -1 if none; used when the piece is not over a real bag cell.</param>
        /// <param name="overBag">Piece is over the bag or within one cell of it.</param>
        /// <param name="pointerCell">Bag cell under the piece (may be outside the 4×4 grid).</param>
        public static DropTarget? ResolveTarget(bool overSupplies, int hotSlot, int fingerSlot, bool overBag,
            Cell pointerCell, Cell grabOffset)
        {
            if (overSupplies) return DropTarget.Supplies;
            if (hotSlot >= 0) return DropTarget.StashAt(hotSlot);
            bool pieceInGrid = overBag && pointerCell.X >= 0 && pointerCell.Y >= 0
                               && pointerCell.X < BackpackGrid.Width && pointerCell.Y < BackpackGrid.Height;
            if (!pieceInGrid && fingerSlot >= 0) return DropTarget.StashAt(fingerSlot);
            if (overBag) return DropTarget.Bag(AnchorFromPointer(pointerCell, grabOffset));
            return null;
        }
    }
}
