using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Core
{
    public class ShopDefTests
    {
        static readonly ShopDef S = GdV1.Build().Shop;

        [Test]
        public void Shop_FirstShop() =>
            Assert.That(S.FirstShop, Is.EqualTo(new[] { "tennis-ball", "bone-biscuit", "frisbee" }));

        [TestCase("tennis-ball", 1)]
        [TestCase("bone-boomerang", 1)]
        [TestCase("frisbee", 1)]
        [TestCase("fish-toy", 1)]
        [TestCase("water-balloon", 1)]
        [TestCase("banana-peel", 1)]
        [TestCase("bone-biscuit", 1)]
        [TestCase("rubber-chicken", 2)]
        [TestCase("kibble-bag", 2)]
        [TestCase("rope-knot", 2)]
        [TestCase("mud-ball", 3)]
        [TestCase("treat-jar", 3)]
        public void Shop_UnlockWaves(string id, int wave) => Assert.That(S.UnlockWave[id], Is.EqualTo(wave));

        [Test]
        public void Shop_UnlockCoversAll12Items() =>
            Assert.That(S.UnlockWave.Keys, Is.EquivalentTo(GdV1.Build().Items.Select(i => i.Id)));

        [Test]
        public void Shop_Guarantee_And_CardCount()
        {
            Assert.That((S.AntiAirGuaranteeWave, S.AntiAirGuaranteeItem, S.AntiAirGuaranteeSlot), Is.EqualTo((3, "frisbee", 2)));
            Assert.That(S.CardCount, Is.EqualTo(3));
        }
    }
}
