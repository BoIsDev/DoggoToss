using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>M7 group B: every toy has its own hit look and voice.</summary>
    public class WeaponFxTests
    {
        [Test]
        public void EveryToy_HasItsOwnFxSet()
        {
            foreach (var d in GdV1.Build().Items)
                Assert.That(WeaponFx.TryFor(d.Id, out _), Is.True, $"{d.Id} has no FxSet");
        }

        [Test]
        public void AttackToys_LookDifferent()
        {
            var attacks = GdV1.Build().Items.Where(d => d.Kind == ItemKind.Attack).ToArray();
            var looks = attacks.Select(d => { var f = WeaponFx.For(d.Id); return $"{f.Spark}|{f.Bits}|{f.BitCount}"; }).ToArray();
            Assert.That(looks.Distinct().Count(), Is.EqualTo(attacks.Length), "two toys share a spark + debris look");
        }

        [Test]
        public void SignatureWords()
        {
            Assert.That(WeaponFx.For("rubber-chicken").Word, Is.EqualTo(WeaponFx.Squeak));
            Assert.That(WeaponFx.For("banana-peel").Word, Is.EqualTo(WeaponFx.Slip));
            Assert.That(WeaponFx.For("tennis-ball").Word, Is.Empty);
        }

        [Test]
        public void UnknownToy_GetsPlainSet()
        {
            Assert.That(WeaponFx.TryFor("ice-pop", out _), Is.False);
            Assert.That(WeaponFx.For("ice-pop").BitCount, Is.GreaterThan(0));
            Assert.That(WeaponFx.For(null).Pitch, Is.EqualTo(1f));
        }
    }
}
