using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class ItemPaletteTests
    {
        [Test]
        public void ShortNames_AreUniqueAcrossAllItems()
        {
            var names = GdV1.Build().Items.Select(i => ItemPalette.ShortName(i)).ToList();
            Assert.That(names, Is.Unique);
            Assert.That(ItemPalette.ShortName(GdV1.Build().Item("bone-biscuit")), Is.EqualTo("Biscuit"));
        }

        [Test]
        public void Percent_HasNoSpace() => Assert.That(ItemPalette.Percent(0.2f), Is.EqualTo("20%"));
    }
}
