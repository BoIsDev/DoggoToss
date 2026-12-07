using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class StashTests
    {
        [Test]
        public void Stash_FirstEmpty_FullReturnsMinus1()
        {
            var b = GdV1.Build();
            var run = new RunState(b);
            Assert.That(run.Stash.FirstEmpty(), Is.EqualTo(0));
            for (int i = 0; i < Stash.Capacity; i++) run.Stash.Put(i, run.CreateItem(b.Item("tennis-ball")));
            Assert.That(run.Stash.FirstEmpty(), Is.EqualTo(-1));
            Assert.Throws<System.InvalidOperationException>(() => run.Stash.Put(0, run.CreateItem(b.Item("mud-ball"))));
        }

        [Test]
        public void Stash_SlotsKeepPosition()
        {
            var b = GdV1.Build();
            var run = new RunState(b);
            var x = run.CreateItem(b.Item("tennis-ball"));
            var y = run.CreateItem(b.Item("mud-ball"));
            run.Stash.Put(1, x);
            run.Stash.Put(2, y);
            Assert.That(run.Stash.Remove(x.Uid), Is.True);
            Assert.That(run.Stash.IsEmpty(1), Is.True);
            Assert.That(run.Stash.TryFind(y.Uid, out var slot), Is.True);
            Assert.That(slot, Is.EqualTo(2));
            Assert.That(run.Stash.FirstEmpty(), Is.EqualTo(0));
        }
    }
}
