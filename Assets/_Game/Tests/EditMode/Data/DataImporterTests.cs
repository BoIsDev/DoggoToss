using System.IO;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Data;
using DoggoToss.Editor;
using NUnit.Framework;
using UnityEditor;

namespace DoggoToss.Tests.Data
{
    public class DataImporterTests
    {
        [Test]
        public void Rebuild_RoundTrip_EqualsGdV1()
        {
            DataImporter.RebuildV1();
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfigSO>(DataImporter.ConfigPath);
            Assert.That(config, Is.Not.Null);
            AssertEqual(config.ToDef(), GdV1.Build());
        }

        [Test]
        public void Rebuild_Twice_IsIdempotent()
        {
            DataImporter.RebuildV1();
            var first = Fingerprint();
            DataImporter.RebuildV1();
            Assert.That(Fingerprint(), Is.EqualTo(first));
        }

        static string Fingerprint()
        {
            var files = Directory.GetFiles(DataImporter.DataRoot, "*.asset*", SearchOption.AllDirectories)
                .OrderBy(f => f);
            return string.Join("\n", files.Select(f => f + ":" + File.ReadAllText(f).GetHashCode()));
        }

        static void AssertEqual(BalanceDef actual, BalanceDef expected)
        {
            Assert.That(actual.Version, Is.EqualTo(expected.Version));
            Assert.That(actual.Items.Count, Is.EqualTo(expected.Items.Count));
            for (int i = 0; i < expected.Items.Count; i++)
            {
                var a = actual.Items[i];
                var e = expected.Items[i];
                Assert.That(a.Id, Is.EqualTo(e.Id));
                Assert.That(a.Name, Is.EqualTo(e.Name));
                Assert.That(a.Kind, Is.EqualTo(e.Kind));
                Assert.That(a.Footprint.Cells, Is.EqualTo(e.Footprint.Cells), e.Id);
                Assert.That(a.Price, Is.EqualTo(e.Price));
                Assert.That(a.BaseDamage, Is.EqualTo(e.BaseDamage));
                Assert.That(a.Cooldown, Is.EqualTo(e.Cooldown));
                Assert.That(a.Range, Is.EqualTo(e.Range));
                Assert.That(a.Targets, Is.EqualTo(e.Targets));
                Assert.That(a.LevelStats.Keys, Is.EquivalentTo(e.LevelStats.Keys), e.Id);
                foreach (var key in e.LevelStats.Keys)
                    Assert.That(a.LevelStats[key], Is.EqualTo(e.LevelStats[key]), $"{e.Id}.{key}");
            }

            Assert.That(actual.Enemies.Count, Is.EqualTo(expected.Enemies.Count));
            for (int i = 0; i < expected.Enemies.Count; i++)
            {
                var a = actual.Enemies[i];
                var e = expected.Enemies[i];
                Assert.That((a.Id, a.Code, a.Name, a.HpFactor, a.FixedHp, a.SpeedFactor, a.Armor, a.LeakDamage, a.FromWave, a.Flying),
                    Is.EqualTo((e.Id, e.Code, e.Name, e.HpFactor, e.FixedHp, e.SpeedFactor, e.Armor, e.LeakDamage, e.FromWave, e.Flying)));
            }

            Assert.That(actual.Waves.Select(w => (w.Number, w.SpawnCodes)),
                Is.EqualTo(expected.Waves.Select(w => (w.Number, w.SpawnCodes))));

            var ae = actual.Economy;
            var ee = expected.Economy;
            Assert.That((ae.StartCoins, ae.StartHp, ae.SellRatio, ae.RerollBase),
                Is.EqualTo((ee.StartCoins, ee.StartHp, ee.SellRatio, ee.RerollBase)));
            Assert.That(ae.WaveRewards, Is.EqualTo(ee.WaveRewards));
        }
    }
}
