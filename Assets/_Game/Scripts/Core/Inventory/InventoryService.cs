using System;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>
    /// The only writer of bag/stash/coins during Prepare. Every operation validates fully before mutating,
    /// so a failed operation leaves the run untouched.
    /// </summary>
    public sealed class InventoryService
    {
        readonly RunState _run;

        public event Action Changed;

        public InventoryService(RunState run) { _run = run; }

        public bool HasAttackItemInBag() => _run.Bag.Items.Any(i => i.Def.Kind == ItemKind.Attack);

        public int SellPrice(int uid)
        {
            var item = Find(uid, out _);
            return item == null ? 0 : (int)Math.Floor(item.Invested * (double)_run.Balance.Economy.SellRatio);
        }

        /// <summary>M44: the run's items changed from outside (a start kit was placed).</summary>
        internal void NotifyChanged() => Changed?.Invoke();

        /// <summary>Puts a new level-1 item in the first free stash slot without charging coins. Null when full.</summary>
        public ItemInstance AddToStash(ItemDef def) => AddToStash(def, 1, def.Price);

        /// <summary>M44: a bought level-n card — the item keeps what was paid as its invested coins (sell refund).</summary>
        public ItemInstance AddToStash(ItemDef def, int level, int invested)
        {
            int slot = _run.Stash.FirstEmpty();
            if (slot < 0) return null;
            var item = _run.CreateItem(def, level);
            item.Invested = invested;
            _run.Stash.Put(slot, item);
            Changed?.Invoke();
            return item;
        }

        public InvResult MoveToBag(int uid, Cell anchor)
        {
            var item = Find(uid, out _);
            if (item == null) return InvResult.Fail(InvError.UnknownItem);
            if (!_run.Bag.CanPlace(item.Def, anchor, uid)) return InvResult.Fail(PlaceError(item.Def, anchor));

            Detach(uid);
            _run.Bag.Place(item, anchor);
            Changed?.Invoke();
            return InvResult.Success;
        }

        public InvResult MoveToStash(int uid, int slot)
        {
            var item = Find(uid, out _);
            if (item == null) return InvResult.Fail(InvError.UnknownItem);
            var error = StashError(uid, slot);
            if (error != InvError.None) return InvResult.Fail(error);

            Detach(uid);
            _run.Stash.Put(slot, item);
            Changed?.Invoke();
            return InvResult.Success;
        }

        public InvResult Merge(int sourceUid, int targetUid)
        {
            var source = Find(sourceUid, out _);
            var target = Find(targetUid, out var targetInBag);
            if (source == null || target == null) return InvResult.Fail(InvError.UnknownItem);
            if (sourceUid == targetUid) return InvResult.Fail(InvError.SameItem);
            if (!targetInBag) return InvResult.Fail(InvError.TargetNotInBag);
            var error = MergeError(source, target);
            if (error != InvError.None) return InvResult.Fail(error);

            Detach(sourceUid);
            target.Level++;
            target.Invested += source.Invested;
            Changed?.Invoke();
            return InvResult.Success;
        }

        public InvResult Sell(int uid)
        {
            if (Find(uid, out _) == null) return InvResult.Fail(InvError.UnknownItem);
            int price = SellPrice(uid);

            Detach(uid);
            _run.Coins += price;
            Changed?.Invoke();
            return InvResult.Success;
        }

        public DropPreview Preview(int uid, DropTarget target)
        {
            var item = Find(uid, out _);
            if (item == null) return DropPreview.Invalid(InvError.UnknownItem);

            switch (target.Kind)
            {
                case DropTargetKind.Supplies:
                    return new DropPreview(DropKind.Sell, sellPrice: SellPrice(uid));

                case DropTargetKind.StashSlot:
                    var stashError = StashError(uid, target.Slot);
                    return stashError == InvError.None ? new DropPreview(DropKind.Stash) : DropPreview.Invalid(stashError);

                default:
                    if (_run.Bag.CanPlace(item.Def, target.Anchor, uid)) return new DropPreview(DropKind.Place);

                    // Not placeable: it is a merge only when it covers exactly one other item that can absorb it.
                    // Cells hanging outside the grid are ignored for this check.
                    var covered = _run.Bag.OverlappedUids(item.Def, target.Anchor, uid);
                    if (covered.Count != 1) return DropPreview.Invalid(PlaceError(item.Def, target.Anchor));
                    var other = _run.Bag.Get(covered.First());
                    if (other.Def != item.Def) return DropPreview.Invalid(InvError.Overlap);
                    var mergeError = MergeError(item, other);
                    return mergeError == InvError.None
                        ? new DropPreview(DropKind.Merge, targetUid: other.Uid)
                        : DropPreview.Invalid(mergeError);
            }
        }

        public InvResult Drop(int uid, DropTarget target)
        {
            var preview = Preview(uid, target);
            switch (preview.Kind)
            {
                case DropKind.Place: return MoveToBag(uid, target.Anchor);
                case DropKind.Merge: return Merge(uid, preview.TargetUid);
                case DropKind.Stash: return MoveToStash(uid, target.Slot);
                case DropKind.Sell: return Sell(uid);
                default: return InvResult.Fail(preview.Error);
            }
        }

        ItemInstance Find(int uid, out bool inBag)
        {
            var item = _run.Bag.Get(uid);
            inBag = item != null;
            if (item != null) return item;
            return _run.Stash.TryFind(uid, out var slot) ? _run.Stash.Get(slot) : null;
        }

        void Detach(int uid)
        {
            if (!_run.Bag.Remove(uid)) _run.Stash.Remove(uid);
        }

        InvError PlaceError(ItemDef def, Cell anchor)
        {
            foreach (var offset in def.Footprint.Cells)
                if (!_run.Bag.InBounds(anchor + offset)) return InvError.OutOfBounds;
            return InvError.Overlap;
        }

        InvError StashError(int uid, int slot)
        {
            if (slot < 0 || slot >= Stash.Capacity) return InvError.OutOfBounds;
            var occupant = _run.Stash.Get(slot);
            return occupant == null || occupant.Uid == uid ? InvError.None : InvError.SlotOccupied;
        }

        static InvError MergeError(ItemInstance source, ItemInstance target)
        {
            if (source.Def != target.Def || source.Level != target.Level) return InvError.NotMergeable;
            return target.Level >= ItemInstance.MaxLevel ? InvError.MaxLevel : InvError.None;
        }
    }
}
