using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class InventoryServiceTests
    {
        BalanceDef _b;
        RunState _run;
        InventoryService _svc;
        int _bone, _tennis, _water;

        [SetUp]
        public void SetUp()
        {
            _b = GdV1.Build();
            _run = RunFactory.NewRun(_b);
            _svc = new InventoryService(_run);
            _bone = _run.Bag.Items.First(i => i.Def.Id == "bone-boomerang").Uid;
            _tennis = _run.Bag.Items.First(i => i.Def.Id == "tennis-ball").Uid;
            _water = _run.Stash.Get(0).Uid;
        }

        [Test]
        public void MoveToBag_FromStash_Places()
        {
            Assert.That(_svc.MoveToBag(_water, new Cell(3, 3)).Ok, Is.True);
            Assert.That(_run.Bag.UidAt(new Cell(3, 3)), Is.EqualTo(_water));
            Assert.That(_run.Stash.IsEmpty(0), Is.True);
        }

        [Test]
        public void MoveToBag_Overlap_FailsStateUnchanged()
        {
            var r = _svc.MoveToBag(_water, new Cell(0, 0));
            Assert.That(r.Ok, Is.False);
            Assert.That(r.Error, Is.EqualTo(InvError.Overlap));
            Assert.That(_run.Stash.Get(0).Uid, Is.EqualTo(_water));
            Assert.That(_run.Bag.UidAt(new Cell(0, 0)), Is.EqualTo(_bone));
        }

        [Test]
        public void MoveToBag_OutOfBounds_Fails()
        {
            Assert.That(_svc.MoveToBag(_water, new Cell(4, 0)).Error, Is.EqualTo(InvError.OutOfBounds));
        }

        [Test]
        public void MoveToBag_UnknownUid_Fails()
        {
            Assert.That(_svc.MoveToBag(999, new Cell(3, 3)).Error, Is.EqualTo(InvError.UnknownItem));
        }

        [Test]
        public void MoveToStash_FromBag_ToEmptySlot()
        {
            Assert.That(_svc.MoveToStash(_tennis, 3).Ok, Is.True);
            Assert.That(_run.Stash.Get(3).Uid, Is.EqualTo(_tennis));
            Assert.That(_run.Bag.Get(_tennis), Is.Null);
        }

        [Test]
        public void MoveToStash_OccupiedSlot_Fails()
        {
            Assert.That(_svc.MoveToStash(_tennis, 0).Error, Is.EqualTo(InvError.SlotOccupied));
            Assert.That(_run.Bag.Get(_tennis), Is.Not.Null);
        }

        [Test]
        public void MoveToStash_Full_FromBag_Fails()
        {
            for (int i = 0; i < 4; i++) Assert.That(_svc.AddToStash(_b.Item("mud-ball")), Is.Not.Null);
            Assert.That(_svc.AddToStash(_b.Item("mud-ball")), Is.Null);
            for (int slot = 0; slot < Stash.Capacity; slot++)
                Assert.That(_svc.MoveToStash(_tennis, slot).Ok, Is.False);
            Assert.That(_run.Bag.Get(_tennis), Is.Not.Null);
        }

        [Test]
        public void Merge_L1L1_ToL2_KeepsTargetAnchor_SumsInvested()
        {
            var src = _svc.AddToStash(_b.Item("tennis-ball"));
            Assert.That(_svc.Merge(src.Uid, _tennis).Ok, Is.True);
            var t = _run.Bag.Get(_tennis);
            Assert.That(t.Level, Is.EqualTo(2));
            Assert.That(t.Invested, Is.EqualTo(12));
            Assert.That(_run.Bag.TryGetAnchor(_tennis, out var a) && a == new Cell(2, 0), Is.True);
            Assert.That(_run.Stash.TryFind(src.Uid, out _), Is.False);
        }

        [Test]
        public void Merge_ChainToL4_ThenMaxLevel()
        {
            for (int level = 1; level <= 3; level++)
            {
                var src = _run.CreateItem(_b.Item("tennis-ball"), level);
                _run.Stash.Put(1, src);
                Assert.That(_svc.Merge(src.Uid, _tennis).Ok, Is.True, $"merge at level {level}");
            }
            Assert.That(_run.Bag.Get(_tennis).Level, Is.EqualTo(4));
            Assert.That(_run.Bag.Get(_tennis).Invested, Is.EqualTo(48));
            var extra = _run.CreateItem(_b.Item("tennis-ball"), 4);
            _run.Stash.Put(1, extra);
            Assert.That(_svc.Merge(extra.Uid, _tennis).Error, Is.EqualTo(InvError.MaxLevel));
        }

        [Test]
        public void Merge_DifferentLevel_Rejected()
        {
            var src = _run.CreateItem(_b.Item("tennis-ball"), 2);
            _run.Stash.Put(1, src);
            Assert.That(_svc.Merge(src.Uid, _tennis).Error, Is.EqualTo(InvError.NotMergeable));
            Assert.That(_run.Bag.Get(_tennis).Level, Is.EqualTo(1));
        }

        [Test]
        public void Merge_DifferentType_Rejected()
        {
            Assert.That(_svc.Merge(_water, _tennis).Error, Is.EqualTo(InvError.NotMergeable));
        }

        [Test]
        public void Merge_Self_Rejected()
        {
            Assert.That(_svc.Merge(_tennis, _tennis).Error, Is.EqualTo(InvError.SameItem));
        }

        [Test]
        public void Merge_TargetInStash_TargetNotInBag()
        {
            var src = _svc.AddToStash(_b.Item("water-balloon"));
            Assert.That(_svc.Merge(src.Uid, _water).Error, Is.EqualTo(InvError.TargetNotInBag));
        }

        [Test]
        public void Sell_Biscuit_Gives5()
        {
            _run.Coins = 11;
            var biscuit = _svc.AddToStash(_b.Item("bone-biscuit"));
            Assert.That(_svc.Sell(biscuit.Uid).Ok, Is.True);
            Assert.That(_run.Coins, Is.EqualTo(16));
            Assert.That(_run.Stash.TryFind(biscuit.Uid, out _), Is.False);
        }

        [Test]
        public void Sell_TwoTennisMergedL2_Gives9()
        {
            var src = _svc.AddToStash(_b.Item("tennis-ball"));
            _svc.Merge(src.Uid, _tennis);
            Assert.That(_svc.SellPrice(_tennis), Is.EqualTo(9));
            Assert.That(_svc.Sell(_tennis).Ok, Is.True);
            Assert.That(_run.Coins, Is.EqualTo(18 + 9));
        }

        [Test]
        public void Preview_Supplies_ShowsPrice()
        {
            var p = _svc.Preview(_bone, DropTarget.Supplies);
            Assert.That(p.Kind, Is.EqualTo(DropKind.Sell));
            Assert.That(p.SellPrice, Is.EqualTo(6));
        }

        [Test]
        public void Changed_FiresOnlyOnSuccess()
        {
            int fired = 0;
            _svc.Changed += () => fired++;
            _svc.MoveToBag(_water, new Cell(0, 0));
            Assert.That(fired, Is.EqualTo(0));
            _svc.MoveToBag(_water, new Cell(3, 3));
            Assert.That(fired, Is.EqualTo(1));
        }

        [Test]
        public void Drop_BagAnchor_DispatchesToPlaceAndMerge()
        {
            Assert.That(_svc.Drop(_water, DropTarget.Bag(new Cell(3, 3))).Ok, Is.True);
            var src = _svc.AddToStash(_b.Item("tennis-ball"));
            Assert.That(_svc.Preview(src.Uid, DropTarget.Bag(new Cell(2, 0))).Kind, Is.EqualTo(DropKind.Merge));
            Assert.That(_svc.Drop(src.Uid, DropTarget.Bag(new Cell(2, 0))).Ok, Is.True);
            Assert.That(_run.Bag.Get(_tennis).Level, Is.EqualTo(2));
        }

        [Test]
        public void Drop_OntoTwoItems_IsInvalid()
        {
            var fr = _svc.AddToStash(_b.Item("frisbee"));
            var p = _svc.Preview(fr.Uid, DropTarget.Bag(new Cell(1, 0)));
            Assert.That(p.Kind, Is.EqualTo(DropKind.Invalid));
            Assert.That(p.Error, Is.EqualTo(InvError.Overlap));
        }

        // ---- Review Focus ----

        [Test]
        public void Preview_NeverMutatesState()
        {
            var src = _svc.AddToStash(_b.Item("tennis-ball"));
            var before = Snapshot();
            int fired = 0;
            _svc.Changed += () => fired++;
            foreach (var uid in new[] { _bone, _tennis, _water, src.Uid })
            {
                for (int x = -1; x <= 4; x++)
                    for (int y = -1; y <= 4; y++)
                        _svc.Preview(uid, DropTarget.Bag(new Cell(x, y)));
                for (int s = 0; s < Stash.Capacity; s++) _svc.Preview(uid, DropTarget.StashAt(s));
                _svc.Preview(uid, DropTarget.Supplies);
            }
            Assert.That(Snapshot(), Is.EqualTo(before));
            Assert.That(fired, Is.EqualTo(0));
        }

        [Test]
        public void Drop_OnOwnPosition_IsNoOpPlace()
        {
            var p = _svc.Preview(_bone, DropTarget.Bag(new Cell(0, 0)));
            Assert.That(p.Kind, Is.EqualTo(DropKind.Place));
            Assert.That(_svc.Drop(_bone, DropTarget.Bag(new Cell(0, 0))).Ok, Is.True);
            Assert.That(_run.Bag.TryGetAnchor(_bone, out var a) && a == new Cell(0, 0), Is.True);
            Assert.That(_svc.Drop(_water, DropTarget.StashAt(0)).Ok, Is.True);
            Assert.That(_run.Stash.Get(0).Uid, Is.EqualTo(_water));
        }

        [Test]
        public void Drop_MergeAllowed_WhenSourceOverhangsGrid()
        {
            var bigTarget = _svc.AddToStash(_b.Item("frisbee"));
            Assert.That(_svc.MoveToStash(_tennis, 2).Ok, Is.True);
            Assert.That(_svc.MoveToBag(bigTarget.Uid, new Cell(2, 0)).Ok, Is.True);
            var src = _svc.AddToStash(_b.Item("frisbee"));
            var p = _svc.Preview(src.Uid, DropTarget.Bag(new Cell(3, 0)));
            Assert.That(p.Kind, Is.EqualTo(DropKind.Merge));
            Assert.That(p.TargetUid, Is.EqualTo(bigTarget.Uid));
            Assert.That(_svc.Drop(src.Uid, DropTarget.Bag(new Cell(3, 0))).Ok, Is.True);
            Assert.That(_run.Bag.Get(bigTarget.Uid).Level, Is.EqualTo(2));
        }

        [Test]
        public void Merge_FromStash_ClearsSlot()
        {
            var src = _svc.AddToStash(_b.Item("tennis-ball"));
            _run.Stash.TryFind(src.Uid, out var slot);
            int before = _run.Bag.Items.Count() + _run.Stash.Items.Count();
            Assert.That(_svc.Drop(src.Uid, DropTarget.Bag(new Cell(2, 0))).Ok, Is.True);
            Assert.That(_run.Stash.IsEmpty(slot), Is.True);
            Assert.That(_run.Bag.Items.Count() + _run.Stash.Items.Count(), Is.EqualTo(before - 1));
        }

        [Test]
        public void Sell_LastAttackItem_DisablesBattle()
        {
            Assert.That(_svc.HasAttackItemInBag(), Is.True);
            Assert.That(_svc.Sell(_tennis).Ok, Is.True);
            Assert.That(_svc.HasAttackItemInBag(), Is.True);
            Assert.That(_svc.Sell(_bone).Ok, Is.True);
            Assert.That(_svc.HasAttackItemInBag(), Is.False);
        }

        string Snapshot() => InventorySnapshot.Of(_run);
    }
}
