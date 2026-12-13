using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>M44: start kits, smart shop rules and the counter table travel on the levels' balance (level 1 = GD).</summary>
    public class LevelKitsTests
    {
        static readonly BalanceDef Gd = GdV1.Build();

        [Test]
        public void Level1_HasNoKits_NoShopRules()
        {
            var l1 = Levels.Build(Gd, 1);
            Assert.That(l1.StartKits, Is.Null);
            Assert.That(l1.ShopRules, Is.Null);
            Assert.That(l1.Shop, Is.SameAs(Gd.Shop));
        }

        [Test]
        public void Levels2To5_HaveThreeKits_ClassicLast_SmartShop()
        {
            for (int level = 2; level <= Levels.Count; level++)
            {
                var b = Levels.Build(Gd, level);
                Assert.That(b.StartKits.Count, Is.EqualTo(3), $"L{level}");
                Assert.That(b.StartKits[2].Id, Is.EqualTo("classic"), $"L{level}");
                Assert.That(b.StartKits.Select(k => k.Id).Distinct().Count(), Is.EqualTo(3), $"L{level}");
                Assert.That(b.ShopRules, Is.Not.Null, $"L{level}");
                Assert.That(b.ShopRules.NoDuplicates, Is.True);
                Assert.That(b.ShopRules.CounterWeight, Is.EqualTo(2));
                Assert.That(b.ShopRules.Level2FromWave, Is.EqualTo(3));
                Assert.That(b.ShopRules.Level2Chance, Is.EqualTo(0.15f));
                Assert.That(b.ShopRules.Level2PriceFactor, Is.EqualTo(1.5f));
            }
        }

        [Test]
        public void ClassicKit_IsTheGdStart()
        {
            var classic = Levels.Build(Gd, 2).StartKits[2];
            Assert.That(classic.Bag.Select(p => (p.item, p.at)),
                Is.EqualTo(new[] { ("bone-boomerang", new Cell(0, 0)), ("tennis-ball", new Cell(2, 0)) }));
            Assert.That(classic.Stash, Is.EqualTo(new[] { "water-balloon" }));
        }

        [Test]
        public void EveryKit_FitsTheBag_HasAnAttack_ValueIn22To26()
        {
            for (int level = 2; level <= Levels.Count; level++)
            {
                var b = Levels.Build(Gd, level);
                foreach (var kit in b.StartKits)
                {
                    var run = new RunState(b);
                    foreach (var (id, at) in kit.Bag)
                    {
                        var def = b.Item(id);
                        Assert.That(run.Bag.CanPlace(def, at), $"L{level} {kit.Id}: {id} at {at}");
                        run.Bag.Place(run.CreateItem(def), at);
                    }
                    Assert.That(kit.Stash.Count, Is.InRange(0, Stash.Capacity));
                    Assert.That(kit.Bag.Any(p => b.Item(p.item).Kind == ItemKind.Attack), $"L{level} {kit.Id}: no attack item");
                    int value = kit.Bag.Sum(p => b.Item(p.item).Price) + kit.Stash.Sum(id => b.Item(id).Price);
                    Assert.That(value, Is.InRange(22, 26), $"L{level} {kit.Id} worth {value}");
                    Assert.That(kit.Name, Is.Not.Empty);
                    Assert.That(kit.Blurb, Is.Not.Empty);
                }
            }
        }

        [Test]
        public void Counters_MatchTheSpecTable()
        {
            Assert.That(Counters.For('A'), Is.EquivalentTo(new[] { "frisbee", "kibble-bag" }));
            Assert.That(Counters.For('R'), Is.EquivalentTo(new[] { "fish-toy", "water-balloon" }));
            Assert.That(Counters.For('M'), Is.EquivalentTo(new[] { "tennis-ball", "kibble-bag" }));
            Assert.That(Counters.For('C'), Is.EquivalentTo(new[] { "water-balloon", "banana-peel", "rope-knot" }));
            Assert.That(Counters.For('T'), Is.EquivalentTo(new[] { "fish-toy", "mud-ball" }));
            Assert.That(Counters.For('O'), Is.EquivalentTo(new[] { "banana-peel", "rope-knot", "rubber-chicken" }));
            Assert.That(Counters.For('P'), Is.EquivalentTo(new[] { "bone-boomerang", "frisbee", "water-balloon" }));
            Assert.That(Counters.For('I'), Is.EquivalentTo(new[] { "fish-toy", "bone-boomerang", "treat-jar" }));
            Assert.That(Counters.For('K'), Is.EquivalentTo(new[] { "fish-toy", "mud-ball", "treat-jar" }));
            Assert.That(Counters.For('B'), Is.Empty);
            Assert.That(Counters.For('Q'), Is.Empty);
            Assert.That(Counters.For('F'), Is.Empty);
            Assert.That(Counters.Answers("treat-jar", 'K'), Is.True);
            Assert.That(Counters.Answers("tennis-ball", 'A'), Is.False);
            foreach (char c in "RMCATOPIK")
                foreach (var id in Counters.For(c)) Assert.DoesNotThrow(() => Gd.Item(id), id);
        }
    }
}
