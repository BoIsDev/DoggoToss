using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Meta
{
    /// <summary>M64: the birth year decides which ads may be shown; in doubt the player is the younger age.</summary>
    public class AgeRulesTests
    {
        [TestCase(2026, AgeGroup.Child)]
        [TestCase(2014, AgeGroup.Child)]
        [TestCase(2013, AgeGroup.Child)] // 12 or 13 in 2026: a child
        [TestCase(2012, AgeGroup.Teen)]
        [TestCase(2008, AgeGroup.Teen)] // 17 or 18: a teen
        [TestCase(2007, AgeGroup.Adult)]
        [TestCase(1906, AgeGroup.Adult)]
        [TestCase(2027, AgeGroup.Unknown)]
        [TestCase(1905, AgeGroup.Unknown)]
        [TestCase(0, AgeGroup.Unknown)]
        public void Group_FromTheBirthYear(int born, AgeGroup group) => Assert.That(AgeRules.GroupOf(born, 2026), Is.EqualTo(group));

        [Test]
        public void ClockSetBack_DoesNotMakeAChildOlderOrRefuseThem()
        {
            Assert.That(AgeRules.GroupOf(2018, 1970), Is.EqualTo(AgeGroup.Child));
            Assert.That(AgeRules.GroupOf(1990, 1970), Is.EqualTo(AgeGroup.Adult));
        }
    }
}
