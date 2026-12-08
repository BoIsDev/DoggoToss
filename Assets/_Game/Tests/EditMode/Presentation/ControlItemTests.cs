using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>IMMUNE shows for toys whose stats slow, root or push — read from data, not a list of ids.</summary>
    public class ControlItemTests
    {
        [Test]
        public void ControlToys_AreTheOnesWithSlowRootOrPush()
        {
            var balance = GdV1.Build();
            var control = balance.Items.Where(BattleView.IsControl).Select(d => d.Id).OrderBy(s => s).ToArray();
            Assert.That(control, Is.EqualTo(new[] { "banana-peel", "rope-knot", "rubber-chicken", "water-balloon" }));
        }

        [Test]
        public void NewToyWithSlow_CountsAsControl()
        {
            var def = new ItemDef("ice-pop", "Ice Pop", ItemKind.Attack, Footprint.Rect(1, 1), 5, 5f, 2f, 0.5f, TargetMask.Ground,
                new System.Collections.Generic.Dictionary<string, float[]> { { StatKeys.SlowDuration, new[] { 1f, 1f, 1f, 1f } } });
            Assert.That(BattleView.IsControl(def), Is.True);
            Assert.That(BattleView.IsControl(null), Is.False);
        }

        [TestCase(StatKeys.CritChance, 0.1f, "10% crit")]
        [TestCase(StatKeys.MaxBounces, 2f, "Bounces 2")]
        [TestCase(StatKeys.MaxTargets, 3f, "Hits 3 enemies")]
        [TestCase(StatKeys.SlowDuration, 1.5f, "Slow 1.5s")]
        [TestCase(StatKeys.Weaken, 0.2f, "Weaken +20% damage taken")]
        public void DetailSkills_ReadAsWords(string key, float value, string expected)
            => Assert.That(ItemDetailPanel.SkillText(key, value), Is.EqualTo(expected));

        [Test]
        public void EveryItemSkill_HasAWordedName()
        {
            foreach (var d in GdV1.Build().Items)
                foreach (var kv in d.LevelStats.Where(kv => kv.Key != StatKeys.CdReduction && kv.Key != StatKeys.DmgBonus && kv.Key != StatKeys.CritBonus))
                    Assert.That(ItemDetailPanel.SkillText(kv.Key, kv.Value[0]), Does.Not.StartWith(kv.Key), $"{d.Id}: {kv.Key}");
        }
    }
}
