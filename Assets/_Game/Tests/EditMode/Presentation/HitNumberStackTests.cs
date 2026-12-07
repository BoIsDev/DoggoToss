using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class HitNumberStackTests
    {
        [Test]
        public void HitsOnSameEnemy_WithinWindow_MergeIntoOneNumber()
        {
            var s = new HitNumberStack(capacity: 8, window: 0.3f);
            var a = s.Add(key: 5, amount: 14, crit: false, now: 0f);
            var b = s.Add(key: 5, amount: 10, crit: false, now: 0.2f);
            Assert.That(b.Slot, Is.EqualTo(a.Slot));
            Assert.That(b.Total, Is.EqualTo(24));
            Assert.That(b.Merged, Is.True);
        }

        [Test]
        public void CritIsSticky_InMergedNumber()
        {
            var s = new HitNumberStack(8, 0.3f);
            s.Add(5, 10, true, 0f);
            Assert.That(s.Add(5, 12, false, 0.1f).Crit, Is.True);
        }

        [Test]
        public void AfterWindow_NewNumber()
        {
            var s = new HitNumberStack(8, 0.3f);
            var a = s.Add(5, 14, false, 0f);
            var b = s.Add(5, 10, false, 0.5f);
            Assert.That(b.Merged, Is.False);
            Assert.That(b.Total, Is.EqualTo(10));
            Assert.That(b.Slot, Is.Not.EqualTo(a.Slot));
        }

        [Test]
        public void DifferentEnemies_DoNotMerge()
        {
            var s = new HitNumberStack(8, 0.3f);
            var a = s.Add(5, 14, false, 0f);
            var b = s.Add(6, 10, false, 0.05f);
            Assert.That(b.Merged, Is.False);
            Assert.That(b.Slot, Is.Not.EqualTo(a.Slot));
        }

        [Test]
        public void MergeWindow_SlidesWithEachHit()
        {
            var s = new HitNumberStack(8, 0.3f);
            s.Add(5, 1, false, 0f);
            s.Add(5, 1, false, 0.25f);
            Assert.That(s.Add(5, 1, false, 0.5f).Total, Is.EqualTo(3), "a steady stream keeps one running total");
        }

        [Test]
        public void SlotsRecycleOldestWhenFull()
        {
            var s = new HitNumberStack(2, 0.3f);
            var a = s.Add(1, 1, false, 0f);
            s.Add(2, 1, false, 0f);
            var c = s.Add(3, 1, false, 0f);
            Assert.That(c.Slot, Is.EqualTo(a.Slot));
        }
    }
}
