namespace DoggoToss.Core
{
    public enum DropTargetKind { BagAnchor, StashSlot, Supplies }

    /// <summary>Where a dragged item is released. Bag targets carry the footprint anchor, not the pointer cell.</summary>
    public readonly struct DropTarget
    {
        public readonly DropTargetKind Kind;
        public readonly Cell Anchor;
        public readonly int Slot;

        DropTarget(DropTargetKind kind, Cell anchor, int slot) { Kind = kind; Anchor = anchor; Slot = slot; }

        public static DropTarget Bag(Cell anchor) => new DropTarget(DropTargetKind.BagAnchor, anchor, -1);
        public static DropTarget StashAt(int slot) => new DropTarget(DropTargetKind.StashSlot, default, slot);
        public static DropTarget Supplies => new DropTarget(DropTargetKind.Supplies, default, -1);
    }

    public enum DropKind { Invalid, Place, Merge, Stash, Sell }

    /// <summary>What a drop would do, computed without touching state.</summary>
    public readonly struct DropPreview
    {
        public readonly DropKind Kind;
        public readonly InvError Error;
        public readonly int TargetUid;
        public readonly int SellPrice;

        public DropPreview(DropKind kind, InvError error = InvError.None, int targetUid = -1, int sellPrice = 0)
        {
            Kind = kind;
            Error = error;
            TargetUid = targetUid;
            SellPrice = sellPrice;
        }

        public static DropPreview Invalid(InvError error) => new DropPreview(DropKind.Invalid, error);
    }
}
