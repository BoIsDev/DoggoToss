using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class BackpackGridTests
    {
        BalanceDef _b;
        RunState _run;
        BackpackGrid _grid;

        [SetUp]
        public void SetUp()
        {
            _b = GdV1.Build();
            _run = new RunState(_b);
            _grid = _run.Bag;
        }

        ItemInstance Make(string id) => _run.CreateItem(_b.Item(id));

        [Test]
        public void CanPlace_InsideBounds()
        {
            Assert.That(_grid.CanPlace(_b.Item("frisbee"), new Cell(2, 2)), Is.True);
            Assert.That(_grid.CanPlace(_b.Item("tennis-ball"), new Cell(3, 3)), Is.True);
        }

        [Test]
        public void CanPlace_RejectsColumn4AndRow4()
        {
            var frisbee = _b.Item("frisbee");
            Assert.That(_grid.CanPlace(frisbee, new Cell(3, 0)), Is.False);
            Assert.That(_grid.CanPlace(frisbee, new Cell(0, 3)), Is.False);
            Assert.That(_grid.CanPlace(frisbee, new Cell(-1, 0)), Is.False);
        }

        [Test]
        public void CanPlace_RejectsOverlap()
        {
            _grid.Place(Make("frisbee"), new Cell(0, 0));
            Assert.That(_grid.CanPlace(_b.Item("tennis-ball"), new Cell(1, 1)), Is.False);
        }

        [Test]
        public void CanPlace_AllowsLGap()
        {
            _grid.Place(Make("bone-boomerang"), new Cell(0, 0));
            Assert.That(_grid.CanPlace(_b.Item("tennis-ball"), new Cell(1, 1)), Is.True);
            Assert.That(_grid.UidAt(new Cell(1, 1)), Is.EqualTo(-1));
        }

        [Test]
        public void CanPlace_IgnoresSelf()
        {
            var fr = Make("frisbee");
            _grid.Place(fr, new Cell(0, 0));
            Assert.That(_grid.CanPlace(fr.Def, new Cell(1, 0), fr.Uid), Is.True);
            Assert.That(_grid.CanPlace(fr.Def, new Cell(1, 0)), Is.False);
        }

        [Test]
        public void Place_Remove_Anchor_Cells()
        {
            var bone = Make("bone-boomerang");
            _grid.Place(bone, new Cell(1, 1));
            Assert.That(_grid.TryGetAnchor(bone.Uid, out var a), Is.True);
            Assert.That(a, Is.EqualTo(new Cell(1, 1)));
            Assert.That(_grid.CellsOf(bone.Uid), Is.EquivalentTo(new[] { new Cell(1, 1), new Cell(2, 1), new Cell(1, 2) }));
            Assert.That(_grid.Remove(bone.Uid), Is.True);
            Assert.That(_grid.UidAt(new Cell(1, 1)), Is.EqualTo(-1));
            Assert.That(_grid.Get(bone.Uid), Is.Null);
        }

        [Test]
        public void Place_Invalid_Throws()
        {
            _grid.Place(Make("frisbee"), new Cell(0, 0));
            Assert.Throws<System.InvalidOperationException>(() => _grid.Place(Make("tennis-ball"), new Cell(0, 0)));
        }

        [Test]
        public void OverlappedUids_IgnoresOutOfBounds()
        {
            var t = Make("tennis-ball");
            _grid.Place(t, new Cell(3, 0));
            var hits = _grid.OverlappedUids(_b.Item("frisbee"), new Cell(3, 0), -1);
            Assert.That(hits, Is.EquivalentTo(new[] { t.Uid }));
        }
    }
}
