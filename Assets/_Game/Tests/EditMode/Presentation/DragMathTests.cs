using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class DragMathTests
    {
        [Test]
        public void AnchorFromPointer_SubtractsGrabOffset() =>
            Assert.That(DragMath.AnchorFromPointer(new Cell(2, 2), new Cell(1, 0)), Is.EqualTo(new Cell(1, 2)));

        [Test]
        public void AnchorFromPointer_AllowsNegative() =>
            Assert.That(DragMath.AnchorFromPointer(new Cell(0, 0), new Cell(1, 1)), Is.EqualTo(new Cell(-1, -1)));

        [Test]
        public void ResolveTarget_SuppliesWinsOverEverything()
        {
            var t = DragMath.ResolveTarget(true, 2, -1, true, new Cell(1, 1), new Cell(0, 0));
            Assert.That(t.HasValue && t.Value.Kind == DropTargetKind.Supplies, Is.True);
        }

        [Test]
        public void ResolveTarget_StashBeatsBag()
        {
            var t = DragMath.ResolveTarget(false, 3, -1, true, new Cell(1, 1), new Cell(0, 0));
            Assert.That(t.HasValue && t.Value.Kind == DropTargetKind.StashSlot && t.Value.Slot == 3, Is.True);
        }

        [Test]
        public void ResolveTarget_BagUsesAnchorFromGrabOffset()
        {
            var t = DragMath.ResolveTarget(false, -1, -1, true, new Cell(3, 2), new Cell(1, 1));
            Assert.That(t.HasValue && t.Value.Kind == DropTargetKind.BagAnchor, Is.True);
            Assert.That(t.Value.Anchor, Is.EqualTo(new Cell(2, 1)));
        }

        [Test]
        public void ResolveTarget_NothingUnderPointer_IsNull() =>
            Assert.That(DragMath.ResolveTarget(false, -1, -1, false, default, default).HasValue, Is.False);

        [Test]
        public void ResolveTarget_PieceInGapBelowGrid_FingerOnStash_IsStash()
        {
            // Piece floats into the gap between bag and stash (cell row 4 = outside the grid), finger is on slot 2.
            var t = DragMath.ResolveTarget(false, -1, 2, true, new Cell(1, 4), new Cell(0, 0));
            Assert.That(t.HasValue && t.Value.Kind == DropTargetKind.StashSlot && t.Value.Slot == 2, Is.True);
        }

        [Test]
        public void ResolveTarget_PieceInsideGrid_BeatsFingerOnStash()
        {
            var t = DragMath.ResolveTarget(false, -1, 2, true, new Cell(1, 3), new Cell(0, 0));
            Assert.That(t.HasValue && t.Value.Kind == DropTargetKind.BagAnchor && t.Value.Anchor == new Cell(1, 3), Is.True);
        }

        [Test]
        public void GrabOffset_FromBagCell_InsideFootprint()
        {
            Assert.That(DragMath.GrabOffset(Footprint.L3, new Cell(0, 0), new Cell(0, 1)), Is.EqualTo(new Cell(0, 1)));
        }

        [Test]
        public void GrabOffset_OnLGapOrOutside_FallsBackToFirstCell()
        {
            Assert.That(DragMath.GrabOffset(Footprint.L3, new Cell(0, 0), new Cell(1, 1)), Is.EqualTo(new Cell(0, 0)));
        }
    }
}
