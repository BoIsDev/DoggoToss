using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class AdjacencyResolverTests
    {
        BalanceDef _b;
        RunState _run;

        [SetUp]
        public void SetUp()
        {
            _b = GdV1.Build();
            _run = new RunState(_b);
        }

        ItemInstance At(string id, int x, int y, int level = 1)
        {
            var item = _run.CreateItem(_b.Item(id), level);
            _run.Bag.Place(item, new Cell(x, y));
            return item;
        }

        [Test]
        public void EdgeAdjacent_Buffs()
        {
            var t = At("tennis-ball", 0, 0);
            var bis = At("bone-biscuit", 1, 0);
            var buffs = AdjacencyResolver.Resolve(_run.Bag);
            Assert.That(buffs[t.Uid].CdReduction, Is.EqualTo(.20f).Within(1e-6f));
            Assert.That(buffs[t.Uid].SourceUids, Is.EquivalentTo(new[] { bis.Uid }));
        }

        [Test]
        public void WouldBuff_ListsEdgeAdjacentAttackItems_NotItself()
        {
            var t = At("tennis-ball", 0, 0);
            var far = At("tennis-ball", 3, 3);
            var bis = At("bone-biscuit", 2, 2);
            var hits = AdjacencyResolver.WouldBuff(_run.Bag, _b.Item("bone-biscuit"), new Cell(1, 0), bis.Uid);
            Assert.That(hits, Is.EquivalentTo(new[] { t.Uid }));
            // moving the biscuit to its own spot next to nothing buffs nothing (its old cells don't count)
            Assert.That(AdjacencyResolver.WouldBuff(_run.Bag, _b.Item("bone-biscuit"), new Cell(0, 3), bis.Uid), Is.Empty);
            Assert.That(far.Uid, Is.Not.EqualTo(t.Uid));
        }

        [Test]
        public void Diagonal_DoesNotBuff()
        {
            var t = At("tennis-ball", 0, 0);
            At("bone-biscuit", 1, 1);
            Assert.That(AdjacencyResolver.Resolve(_run.Bag).ContainsKey(t.Uid), Is.False);
        }

        [Test]
        public void LGap_DoesNotCountAsBoneCell()
        {
            var bone = At("bone-boomerang", 0, 0);
            At("bone-biscuit", 1, 2); // touches the gap (1,1) from below, only diagonal to bone cell (0,1)
            Assert.That(AdjacencyResolver.Resolve(_run.Bag).ContainsKey(bone.Uid), Is.False);
        }

        [Test]
        public void ItemInLGap_IsAdjacentToBone()
        {
            var bone = At("bone-boomerang", 0, 0);
            var jar = At("treat-jar", 1, 1);
            var buffs = AdjacencyResolver.Resolve(_run.Bag);
            Assert.That(buffs[bone.Uid].DmgBonus, Is.EqualTo(.25f).Within(1e-6f));
            Assert.That(buffs[bone.Uid].SourceUids, Is.EquivalentTo(new[] { jar.Uid }));
        }

        [Test]
        public void MultiEdgeContact_CountsOnce()
        {
            var fr = At("frisbee", 0, 0);
            At("bone-biscuit", 0, 2);
            var buffs = AdjacencyResolver.Resolve(_run.Bag);
            Assert.That(buffs[fr.Uid].SourceUids.Count, Is.EqualTo(1));
            Assert.That(buffs[fr.Uid].CdReduction, Is.EqualTo(.20f).Within(1e-6f));
        }

        [Test]
        public void TwoBiscuits_TakesStrongest()
        {
            var t = At("tennis-ball", 1, 1);
            At("bone-biscuit", 2, 1, level: 1);
            At("bone-biscuit", 0, 0, level: 3);
            var buffs = AdjacencyResolver.Resolve(_run.Bag);
            Assert.That(buffs[t.Uid].CdReduction, Is.EqualTo(.30f).Within(1e-6f));
            Assert.That(buffs[t.Uid].SourceUids.Count, Is.EqualTo(2));
        }

        [Test]
        public void BiscuitAndJar_Stack()
        {
            var t = At("tennis-ball", 0, 0);
            At("bone-biscuit", 1, 0);
            At("treat-jar", 0, 1);
            var b = AdjacencyResolver.Resolve(_run.Bag)[t.Uid];
            Assert.That(b.CdReduction, Is.EqualTo(.20f).Within(1e-6f));
            Assert.That(b.DmgBonus, Is.EqualTo(.25f).Within(1e-6f));
            Assert.That(b.CritBonus, Is.EqualTo(.05f).Within(1e-6f));
        }

        [Test]
        public void Support_DoesNotBuffSupport()
        {
            At("bone-biscuit", 0, 0);
            At("treat-jar", 0, 1);
            Assert.That(AdjacencyResolver.Resolve(_run.Bag), Is.Empty);
        }
    }
}
