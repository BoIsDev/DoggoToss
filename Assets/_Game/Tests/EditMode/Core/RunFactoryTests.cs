using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class RunFactoryTests
    {
        [Test]
        public void NewRun_Start18Coins100Hp()
        {
            var run = RunFactory.NewRun(GdV1.Build());
            Assert.That(run.Coins, Is.EqualTo(18));
            Assert.That(run.Hp, Is.EqualTo(100));
            Assert.That(run.MaxHp, Is.EqualTo(100));
        }

        [Test]
        public void NewRun_BoneAt00_TennisAt20_WaterInStash0()
        {
            var run = RunFactory.NewRun(GdV1.Build());
            var bag = run.Bag.Items.ToList();
            Assert.That(bag.Select(i => i.Def.Id), Is.EquivalentTo(new[] { "bone-boomerang", "tennis-ball" }));
            Assert.That(run.Bag.TryGetAnchor(bag.First(i => i.Def.Id == "bone-boomerang").Uid, out var bone), Is.True);
            Assert.That(bone, Is.EqualTo(new Cell(0, 0)));
            Assert.That(run.Bag.TryGetAnchor(bag.First(i => i.Def.Id == "tennis-ball").Uid, out var tennis), Is.True);
            Assert.That(tennis, Is.EqualTo(new Cell(2, 0)));
            Assert.That(run.Stash.Get(0).Def.Id, Is.EqualTo("water-balloon"));
            Assert.That(run.Stash.Items.Count(), Is.EqualTo(1));
            Assert.That(bag.Concat(run.Stash.Items).All(i => i.Level == 1), Is.True);
        }

        [Test]
        public void CreateItem_UidsIncrease_InvestedIsPrice()
        {
            var b = GdV1.Build();
            var run = new RunState(b);
            var a = run.CreateItem(b.Item("frisbee"));
            var c = run.CreateItem(b.Item("tennis-ball"));
            Assert.That(c.Uid, Is.GreaterThan(a.Uid));
            Assert.That(a.Invested, Is.EqualTo(10));
            Assert.That(a.Level, Is.EqualTo(1));
        }
    }
}
